using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RefLab.Infrastructure.Persistence;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Persistence;

/// <summary>
/// The series of numbers the laboratory hands out, under contention.
/// </summary>
/// <remarks>
/// <para>
/// The numbers of a receipt and of a report are handed out from a row of the
/// laboratory's own database, so that two workstations of the same laboratory
/// never issue the same number. The allocation is a compare-and-swap, and
/// the row of a series that does not exist yet is created by the first
/// caller.
/// </para>
/// <para>
/// The creation of that row used to be written as an insert guarded by
/// <c>WHERE NOT EXISTS</c>, which two callers that arrive at the same moment
/// can both pass: the statement is not atomic across the check and the
/// insert, so under the default isolation of SQL Server the second caller
/// was refused by the primary key of the table, and the workstation was
/// told that the series could not be allocated.
/// </para>
/// <para>
/// The tests below are therefore marked with
/// <see cref="SqlServerFactAttribute"/>: they need a database that enforces
/// the uniqueness of the key of the series and that isolates the callers
/// from one another, and the in-memory SQLite harness does neither.
/// </para>
/// </remarks>
public sealed class SequenceAllocationTests
{
    /// <summary>
    /// Ten callers that allocate from a series that does not exist yet
    /// receive ten distinct numbers and no caller is refused.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the case the defect was found in: the first allocation of a
    /// laboratory, when every workstation starts at the same moment.
    /// </para>
    /// <para>
    /// The callers run at the same time, each with its own context and its
    /// own connection, which is what ten workstations are. Every caller must
    /// receive a number, and no two of them may receive the same one.
    /// </para>
    /// </remarks>
    [SqlServerFact]
    public async Task Ten_callers_that_allocate_from_a_new_series_receive_ten_distinct_numbers()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            var kind = SeriesName("Concurrent");

            // The schema of the laboratory is applied once, before the
            // callers of the series start.
            await EnsureSchemaAsync(database);

            var numbers = await Task.WhenAll(
                Enumerable.Range(0, 10).Select(index => AllocateAsync(database, kind, 1984)));

            Assert.Equal(10, numbers.Length);

            // Every caller received a number: none of them was refused.
            Assert.DoesNotContain(0L, numbers);

            // No two callers received the same number.
            Assert.Equal(10, numbers.Distinct().Count());

            // The numbers are the ten numbers of the series: there is neither a
            // duplicate nor a gap between them.
            Assert.Equal(
                Enumerable.Range(1984, 10).Select(value => (long)value).OrderBy(value => value),
                numbers.OrderBy(value => value));
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// A burst of allocations hands out every number of the series once.
    /// </summary>
    /// <remarks>
    /// The compare-and-swap of the allocation loses a race under contention,
    /// and the loser reads the value the winner wrote and tries again. The
    /// number of attempts before the allocation gives up used to be eight,
    /// which was not enough for ten workstations that all issue a receipt at
    /// the same minute: the retries of the losers were spent before the
    /// winners had committed.
    /// </remarks>
    [SqlServerFact]
    public async Task A_burst_of_allocations_hands_out_every_number_once()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            var kind = SeriesName("Burst");

            await EnsureSchemaAsync(database);

            const int callers = 10;
            const int each = 20;

            var tasks = new List<Task<List<long>>>();

            for (var caller = 0; caller < callers; caller++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    var numbers = new List<long>();

                    for (var index = 0; index < each; index++)
                    {
                        numbers.Add(await AllocateAsync(database, kind, 1));
                    }

                    return numbers;
                }));
            }

            var results = await Task.WhenAll(tasks);

            var all = results.SelectMany(numbers => numbers).ToList();

            Assert.Equal(callers * each, all.Count);

            // Every number of the series is handed out exactly once.
            Assert.Equal(all.Count, all.Distinct().Count());

            // The series has no gap: the numbers are 1 .. 200.
            Assert.Equal(
                Enumerable.Range(1, callers * each).Select(value => (long)value),
                all.OrderBy(value => value));
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The allocation of a series never hands out a number below the origin
    /// the laboratory configured.
    /// </summary>
    [SqlServerFact]
    public async Task The_allocation_never_hands_out_a_number_below_the_origin()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            var kind = SeriesName("Origin");

            await EnsureSchemaAsync(database);

            var numbers = await Task.WhenAll(
                Enumerable.Range(0, 4).Select(index => AllocateAsync(database, kind, 1984)));

            Assert.All(numbers, number => Assert.True(number >= 1984));
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The allocation of one series does not disturb the allocation of
    /// another.
    /// </summary>
    [SqlServerFact]
    public async Task The_series_are_independent_of_one_another()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            var reports = SeriesName("Report");
            var payments = SeriesName("Payment");

            await EnsureSchemaAsync(database);

            var reportNumber = await AllocateAsync(database, reports, 1984);
            var paymentNumber = await AllocateAsync(database, payments, 1);

            Assert.Equal(1984, reportNumber);
            Assert.Equal(1, paymentNumber);

            var nextReport = await AllocateAsync(database, reports, 1984);

            Assert.Equal(1985, nextReport);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The name of a series that the test creates.
    /// </summary>
    /// <param name="prefix">The prefix of the name.</param>
    /// <returns>The name of the series.</returns>
    /// <remarks>
    /// The name of a series is a short code, and the column that carries it
    /// is sixteen characters wide. The name the test builds therefore
    /// carries a prefix and a short fragment of a fresh identifier, and it
    /// never exceeds what the column holds.
    /// </remarks>
    private static string SeriesName(string prefix) =>
        prefix.Substring(0, Math.Min(prefix.Length, 6)) + "_" + Guid.NewGuid().ToString("N")[..6];

    /// <summary>
    /// Applies the schema of the laboratory to the database of the run.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <remarks>
    /// The schema is applied once, before the callers of the series start.
    /// Applying a migration is an operation of the owner, not one of the
    /// running laboratory, and two callers that applied the schema at the
    /// same moment would fight over the same tables.
    /// </remarks>
    private static async Task EnsureSchemaAsync(IntegrationTestDatabase database)
    {
        var options = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer(ConnectionStringOf(database))
            .Options;

        await using var context = new RefLabDbContext(options);

        await context.Database.MigrateAsync();
    }

    /// <summary>
    /// Allocates one number from a series, with a context of its own.
    /// </summary>
    /// <param name="database">The database to allocate from.</param>
    /// <param name="kind">The name of the series.</param>
    /// <param name="origin">The origin of the series.</param>
    /// <returns>The number that was reserved.</returns>
    private static async Task<long> AllocateAsync(
        IntegrationTestDatabase database,
        string kind,
        int origin)
    {
        var options = new DbContextOptionsBuilder<RefLabDbContext>()
            .UseSqlServer(ConnectionStringOf(database))
            .Options;

        await using var context = new RefLabDbContext(options);

        var allocator = new DatabaseSequenceAllocator(context);

        return await Task.Run(() => allocator.Next(kind, origin));
    }

    /// <summary>
    /// The connection string of the database the harness created.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>The connection string.</returns>
    private static string ConnectionStringOf(IntegrationTestDatabase database)
    {
        var name = database.DatabaseName
                   ?? throw new InvalidOperationException("The harness did not create a database.");

        var builder = new SqlConnectionStringBuilder(
            IntegrationTestEnvironment.SqlServerConnectionString
            ?? throw new InvalidOperationException("No SQL Server connection string is configured."))
        {
            InitialCatalog = name,
        };

        return builder.ConnectionString;
    }
}
