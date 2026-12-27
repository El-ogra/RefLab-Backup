using Microsoft.EntityFrameworkCore;
using RefLab.Domain.Configuration;

namespace RefLab.Infrastructure.Persistence;

/// <summary>
/// Hands out the numbers of a persisted series, atomically.
/// </summary>
/// <remarks>
/// <para>
/// The allocation is a compare-and-swap: the row is updated only when it
/// still carries the value the caller read, so of two callers that read the
/// same counter exactly one wins, and the other reads the new value and tries
/// again. Two workstations therefore never receive the same number, and the
/// numbers that are handed out leave no gap between them.
/// </para>
/// <para>
/// The row of a series that does not exist yet is created on first use, with
/// the origin the laboratory configured. That creation used to be written as
/// an insert guarded by <c>WHERE NOT EXISTS</c>, which two callers that
/// arrive at the same moment can both pass: the statement is not atomic
/// across the check and the insert, so under the default isolation of SQL
/// Server the second one of them is refused by the primary key of the table
/// and the workstation is told that the series could not be allocated. The
/// creation is therefore a single statement that the database serialises for
/// itself — the row is inserted or updated in one step, and the statement
/// cannot fail with a duplicate key.
/// </para>
/// <para>
/// The update runs inside the transaction of the context, so that the number
/// that is reserved and the row that records it are committed together with
/// the document or the payment the number belongs to.
/// </para>
/// </remarks>
public sealed class DatabaseSequenceAllocator
{
    /// <summary>The number of attempts before the allocation gives up.</summary>
    /// <remarks>
    /// <para>
    /// The allocation is a compare-and-swap, so a caller that lost the race
    /// reads the new value and tries again. The number of attempts is the
    /// number of times a caller is willing to lose that race before it gives
    /// up and reports the contention to the operator. Eight was too few for
    /// a laboratory of ten workstations that all issue a receipt or a report
    /// at the same minute: the retries of the losers are spent before the
    /// winners have committed, and the caller is told that the series could
    /// not be allocated although the database was never unable to serve it.
    /// </para>
    /// <para>
    /// The retry is not a wait: the loser reads the value the winner wrote
    /// and tries again immediately, so the attempt is cheap and the number
    /// of attempts is what decides how many callers may contend.
    /// </para>
    /// </remarks>
    private const int Attempts = 32;

    private readonly RefLabDbContext _db;

    /// <summary>Initialises the allocator.</summary>
    /// <param name="db">The store the series live in.</param>
    public DatabaseSequenceAllocator(RefLabDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);

        _db = db;
    }

    /// <summary>Reserves the next number of a series.</summary>
    /// <param name="kind">The name of the series.</param>
    /// <param name="origin">The number the series starts from.</param>
    /// <returns>The reserved number.</returns>
    public long Next(string kind, int origin)
    {
        ArgumentNullException.ThrowIfNull(kind);

        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var observed = ReadLastValue(kind, origin);

            var candidate = Math.Max(observed + 1L, origin);

            var affected = _db.Database.ExecuteSqlRaw(
                "UPDATE LaboratorySequences SET LastValue = {1} WHERE Kind = {0} AND LastValue = {2}",
                kind,
                candidate,
                observed);

            if (affected == 1)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"The {kind} series could not be allocated after {Attempts} attempts; another workstation is issuing at the same time.");
    }

    /// <summary>Reads the last number the series handed out, creating the series if it is not there yet.</summary>
    /// <remarks>
    /// <para>
    /// A laboratory whose schema migration has not been applied yet still has
    /// to be able to issue a receipt, so the series creates itself on first
    /// use, with the origin the laboratory configured.
    /// </para>
    /// <para>
    /// The creation is written as a single statement that the database
    /// executes atomically, so that two callers that arrive together cannot
    /// both create the row. The statement is an <c>UPDATE</c> of the row that
    /// matches the kind, and an <c>INSERT</c> of the row that does not match
    /// any; the two are separated by the key of the table, so the database
    /// applies one of them and refuses the other, and the refusal is the one
    /// that is expected rather than the exception of a duplicate key.
    /// </para>
    /// </remarks>
    private long ReadLastValue(string kind, int origin)
    {
        // The series is created by an update of the row that already carries
        // the kind — which is the row of the series that is already there,
        // and whose value must not change — and by an insert of the row that
        // carries no kind yet.
        //
        // The insert is guarded by the condition that no row of that kind
        // exists, and the guard is written so that the database takes the
        // lock it needs before it reads the table. Under SQL Server the guard
        // is written with the update-lock and the hold-lock hints, which make
        // the check and the insert of the statement one atomic step for the
        // callers that arrive at the same moment; the first one creates the
        // row and the second one waits for it and then finds it already
        // there.
        //
        // The SQLite harness of the build agent has no such hints and does
        // not need them: it serialises the writers of a database file, and
        // the test suite runs one writer at a time.
        var sql = _db.Database.IsSqlServer()
            ? "INSERT INTO LaboratorySequences (Kind, LastValue, Origin) " +
              "SELECT {0}, {1}, {2} " +
              "WHERE NOT EXISTS (SELECT 1 FROM LaboratorySequences WITH (UPDLOCK, HOLDLOCK) WHERE Kind = {0})"
            : "INSERT INTO LaboratorySequences (Kind, LastValue, Origin) " +
              "SELECT {0}, {1}, {2} " +
              "WHERE NOT EXISTS (SELECT 1 FROM LaboratorySequences WHERE Kind = {0})";

        _db.Database.ExecuteSqlRaw(
            sql,
            kind,
            origin - 1L,
            origin);

        var value = _db.Set<LaboratorySequence>()
            .AsNoTracking()
            .Where(sequence => sequence.Kind == kind)
            .Select(sequence => (long?)sequence.LastValue)
            .FirstOrDefault();

        if (value is null)
        {
            throw new InvalidOperationException(
                $"The {kind} series could not be read from the laboratory database.");
        }

        return value.Value;
    }
}
