using Microsoft.Data.SqlClient;

namespace RefLab.TestSupport;

/// <summary>
/// The guard of the database the automated tests write to.
/// </summary>
/// <remarks>
/// <para>
/// The automated suite creates and drops a database of its own on the server
/// it is pointed at. The guard refuses to run against a database that is not
/// the laboratory's own to create and to drop, and it refuses the names
/// that carry a laboratory, so that a mistake in the configuration of the
/// suite cannot destroy the database of a working laboratory.
/// </para>
/// <para>
/// The names that are refused are the names the laboratory uses
/// (<c>RefLab</c> and <c>RefLabDb</c>), the names of the system databases
/// of the engine (<c>master</c>, <c>msdb</c>, <c>model</c> and
/// <c>tempdb</c>), and the prefix of the databases of the Phase 6 suite
/// (<c>RefLab_Phase6_</c>), which are never touched by an automated run.
/// </para>
/// </remarks>
public static class TestDatabaseGuard
{
    /// <summary>The names the guard refuses.</summary>
    public static readonly IReadOnlyList<string> ForbiddenNames = new[]
    {
        "RefLab",
        "RefLabDb",
        "master",
        "msdb",
        "model",
        "tempdb",
    };

    /// <summary>The prefixes the guard refuses.</summary>
    public static readonly IReadOnlyList<string> ForbiddenPrefixes = new[]
    {
        "RefLab_Phase6_",
    };

    /// <summary>The prefix of the databases the automated suite creates.</summary>
    public const string ManagedPrefix = "RefLab_AutomatedTest_";

    /// <summary>
    /// Whether the name is one the guard refuses.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <returns><see langword="true"/> when the name must not be written to.</returns>
    public static bool IsForbidden(string? databaseName)
    {
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            return true;
        }

        var name = databaseName.Trim();

        var forbidden = ForbiddenNames.Any(candidate =>
            name.Equals(candidate, StringComparison.OrdinalIgnoreCase));

        if (forbidden)
        {
            return true;
        }

        return ForbiddenPrefixes.Any(prefix =>
            name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Checks that the name is one the guard allows.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <exception cref="InvalidOperationException">
    /// The name is one the guard refuses.
    /// </exception>
    public static void EnsureAllowed(string? databaseName)
    {
        if (IsForbidden(databaseName))
        {
            throw new InvalidOperationException(
                "The automated suite refuses the database '" + databaseName +
                "'. The suite creates and drops a database of its own, and it never writes to " +
                "a laboratory or to a database of the Phase 6 suite.");
        }
    }

    /// <summary>
    /// Checks that the connection string does not name a laboratory.
    /// </summary>
    /// <param name="connectionString">The connection string of the suite.</param>
    /// <exception cref="InvalidOperationException">
    /// The connection string names a laboratory.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The database named in the connection string of the suite is the way to
    /// reach the server, not the database the suite writes to: the harness
    /// creates a database of its own, opens every connection it opens against
    /// that database, and drops it again when the run ends. The name in the
    /// connection string is therefore allowed to be the database of the
    /// engine — <c>master</c> is the documented form of the connection string
    /// of the suite — and what must never appear in it is the name of a
    /// laboratory.
    /// </para>
    /// <para>
    /// The database the suite writes to is the one the harness creates, and
    /// it is checked separately by <see cref="EnsureAllowed"/>, which refuses
    /// the system databases of the engine as well as the laboratories.
    /// </para>
    /// </remarks>
    public static void EnsureConnectionAllowed(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        SqlConnectionStringBuilder builder;

        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException(
                "The connection string of the automated suite is not a valid SQL Server connection string.",
                exception);
        }

        if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
        {
            return;
        }

        var name = builder.InitialCatalog.Trim();

        var laboratory = ForbiddenNames.Any(candidate =>
                   candidate is not ("master" or "msdb" or "model" or "tempdb") &&
                   name.Equals(candidate, StringComparison.OrdinalIgnoreCase));

        laboratory |= ForbiddenPrefixes.Any(prefix =>
            name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

        if (laboratory)
        {
            throw new InvalidOperationException(
                "The automated suite refuses the database '" + builder.InitialCatalog +
                "'. The suite creates a database of its own and writes only to that one; it never " +
                "writes to a laboratory or to a database of the Phase 6 suite.");
        }
    }

    /// <summary>
    /// Builds the name of the database the suite creates for one run.
    /// </summary>
    /// <param name="runId">The identifier of the run.</param>
    /// <returns>The name of the database.</returns>
    /// <remarks>
    /// The name carries the prefix of the managed databases, so that a
    /// database left behind by an interrupted run is recognisable as one
    /// that belongs to the suite and may be dropped.
    /// </remarks>
    public static string BuildManagedName(string runId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        return ManagedPrefix + runId;
    }
}
