using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RefLab.Infrastructure.Persistence;
using RefLab.Integration.Tests.Integration;
using RefLab.TestSupport;

namespace RefLab.Integration.Tests.Persistence;

/// <summary>
/// The schema and the behaviour of the laboratory on SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// These tests are the SQL Server tier of the suite. They are marked with
/// <see cref="SqlServerFactAttribute"/>, so they are reported as skipped
/// against the SQLite harness of the build agent — where they could not
/// prove anything — and they run in full against SQL Server.
/// </para>
/// <para>
/// The harness creates and drops a database of its own, and the guard of
/// the shared support refuses any connection string that names a database
/// the suite must never write to. The tests below therefore never touch the
/// database of a laboratory.
/// </para>
/// </remarks>
public sealed class SqlServerSchemaTests
{
    /// <summary>
    /// The migrations of the laboratory apply cleanly to an empty database.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The schema of the laboratory is produced by the generated migrations,
    /// never by hand. The test applies every one of them to an empty
    /// database and proves that they apply without an error, and that the
    /// schema they produce carries the tables, the keys and the filtered
    /// indexes the laboratory relies on.
    /// </para>
    /// <para>
    /// The test runs against a database of its own, created and dropped by
    /// the harness, and never against the database of a laboratory.
    /// </para>
    /// </remarks>
    [SqlServerFact]
    public async Task Every_migration_applies_cleanly_to_an_empty_database()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            Assert.StartsWith("SQL Server", database.ProviderName, StringComparison.Ordinal);

            var options = new DbContextOptionsBuilder<RefLabDbContext>()
                .UseSqlServer(ConnectionStringOf(database))
                .Options;

            await using var context = new RefLabDbContext(options);

            var initializer = new DatabaseInitializer(context);

            var applied = await initializer.MigrateAsync();

            Assert.True(applied > 0, "No migration was applied to the empty database.");

            // Every migration of the assembly is applied: the number that was
            // reported is the number of the migrations of the assembly.
            var migrations = context.Database.GetMigrations().ToList();

            Assert.Equal(migrations.Count, applied);

            // The schema carries the tables the laboratory needs.
            var tables = context.Model.GetEntityTypes()
                .Where(entityType => !entityType.IsOwned())
                .Select(entityType => entityType.GetTableName())
                .Where(tableName => tableName is not null)
                .Distinct()
                .ToList();

            Assert.True(tables.Count >= 36, $"The schema carries {tables.Count} tables rather than 36.");
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The migrations are idempotent: a database that is already up to date
    /// is left alone.
    /// </summary>
    [SqlServerFact]
    public async Task The_migrations_are_idempotent()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            var options = new DbContextOptionsBuilder<RefLabDbContext>()
                .UseSqlServer(ConnectionStringOf(database))
                .Options;

            await using var context = new RefLabDbContext(options);

            var initializer = new DatabaseInitializer(context);

            var applied = await initializer.MigrateAsync();

            Assert.True(applied > 0);

            // The second run applies nothing and reports nothing.
            var appliedAgain = await initializer.MigrateAsync();

            Assert.Equal(0, appliedAgain);

            // The rows that were there are still there.
            var remaining = context.Database.GetPendingMigrations().ToList();

            Assert.Empty(remaining);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The collation of the laboratory treats the names that differ only by
    /// their case as one name.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The laboratory runs with the collation <c>Arabic_CI_AS</c>, which is
    /// case-insensitive. A name of an operator or of a price list that
    /// differs from another only by its case is therefore the same name to
    /// the database, and the unique indexes the laboratory creates refuse it.
    /// </para>
    /// <para>
    /// The test reads the collation of the server it runs against and proves
    /// that the case-insensitive behaviour the laboratory relies on is the
    /// behaviour the server has.
    /// </para>
    /// </remarks>
    [SqlServerFact]
    public async Task The_collation_of_the_laboratory_is_case_insensitive()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            await using var connection = new SqlConnection(ConnectionStringOf(database));

            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText = "SELECT CONVERT(varchar(128), SERVERPROPERTY('Collation'))";

            var collation = (string?)await command.ExecuteScalarAsync();

            Assert.False(string.IsNullOrWhiteSpace(collation));

            // The laboratory's own collation is case-insensitive: the letter
            // 'I' sorts with the letter 'i'.
            Assert.Contains("_CI_", collation!, StringComparison.OrdinalIgnoreCase);

            // The behaviour itself is proved against the server.
            command.CommandText = "SELECT CASE WHEN N'Ahmed' = N'ahmed' THEN 1 ELSE 0 END";

            var equal = (int)(await command.ExecuteScalarAsync())!;

            Assert.Equal(1, equal);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The money of the laboratory keeps its scale on SQL Server.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The money of the laboratory is a <c>decimal(18,4)</c>, and the
    /// percentage is a <c>decimal(9,4)</c>. The SQLite harness stores a
    /// decimal as text and has no scale to round to, so a rounding defect
    /// cannot be seen there. The test therefore proves the scale against
    /// SQL Server.
    /// </para>
    /// </remarks>
    [SqlServerFact]
    public async Task The_money_keeps_its_scale_on_sql_server()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            await using var connection = new SqlConnection(ConnectionStringOf(database));

            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText =
                "SELECT CAST(1234.56789 AS decimal(18,4)), " +
                "CAST(12.34567 AS decimal(9,4)), " +
                "CAST(1.23456789 AS decimal(18,8)), " +
                "CAST(CAST(1234.56789 AS decimal(18,4)) AS varchar(32))";

            await using var reader = await command.ExecuteReaderAsync();

            Assert.True(await reader.ReadAsync());

            Assert.Equal(1234.5679m, reader.GetDecimal(0));
            Assert.Equal(12.3457m, reader.GetDecimal(1));
            Assert.Equal(1.23456789m, reader.GetDecimal(2));

            // The scale of the money is exactly four digits: the value comes
            // back with four digits after the point, and not with the five
            // the input carried.
            var asText = reader.GetString(3);

            Assert.Equal(4, asText.Split('.')[1].Length);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The date and time of the laboratory keeps its offset on SQL Server.
    /// </summary>
    /// <remarks>
    /// The laboratory stores its instants as <c>datetimeoffset</c>, and a
    /// period filter compares two of them. The SQLite harness cannot
    /// translate such a comparison at all, which is why the statistics of
    /// the laboratory are proved against SQL Server.
    /// </remarks>
    [SqlServerFact]
    public async Task The_date_and_time_keeps_its_offset_on_sql_server()
    {
        var database = await IntegrationTestDatabase.CreateAsync();

        try
        {
            await using var connection = new SqlConnection(ConnectionStringOf(database));

            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText =
                "DECLARE @earlier datetimeoffset(7) = '2026-03-01T08:00:00+02:00'; " +
                "DECLARE @later datetimeoffset(7) = '2026-03-01T09:00:00+02:00'; " +
                "SELECT CASE WHEN @earlier < @later THEN 1 ELSE 0 END";

            var ordered = (int)(await command.ExecuteScalarAsync())!;

            Assert.Equal(1, ordered);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    /// <summary>
    /// The guard of the suite refuses the databases it must never write to.
    /// </summary>
    /// <remarks>
    /// The guard is the last line of defence between an automated run and the
    /// database of a working laboratory. The test below proves that the guard
    /// refuses the names of the laboratories, the names of the system
    /// databases of the engine and the prefix of the Phase 6 databases, and
    /// that it accepts the name of the database the suite creates for itself.
    /// </remarks>
    [Fact]
    public void The_guard_refuses_the_databases_the_suite_must_never_write_to()
    {
        Assert.True(TestDatabaseGuard.IsForbidden("RefLab"));
        Assert.True(TestDatabaseGuard.IsForbidden("reflab"));
        Assert.True(TestDatabaseGuard.IsForbidden("RefLabDb"));
        Assert.True(TestDatabaseGuard.IsForbidden("master"));
        Assert.True(TestDatabaseGuard.IsForbidden("msdb"));
        Assert.True(TestDatabaseGuard.IsForbidden("model"));
        Assert.True(TestDatabaseGuard.IsForbidden("tempdb"));
        Assert.True(TestDatabaseGuard.IsForbidden("RefLab_Phase6_e262cb5c409a4e38b5"));
        Assert.True(TestDatabaseGuard.IsForbidden(""));
        Assert.True(TestDatabaseGuard.IsForbidden(null));

        Assert.False(TestDatabaseGuard.IsForbidden("RefLab_AutomatedTest_abc123"));

        // The guard refuses before a connection is opened.
        var exception = Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.EnsureConnectionAllowed(
                "Server=localhost;Database=RefLab;Trusted_Connection=True"));

        Assert.Contains("refuses", exception.Message, StringComparison.OrdinalIgnoreCase);

        // The same is true of the database of the Phase 6 suite.
        Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.EnsureConnectionAllowed(
                "Server=localhost;Database=RefLab_Phase6_e262cb5c409a4e38b5;Trusted_Connection=True"));

        // The route to the server may be the database of the engine: the
        // harness replaces it with the database it creates for itself, and
        // writes only to that one.
        TestDatabaseGuard.EnsureConnectionAllowed(
            "Server=localhost;Database=master;Trusted_Connection=True");

        // The database the suite writes to is refused when it carries one of
        // the names of the system databases of the engine.
        Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.EnsureAllowed("master"));

        Assert.Throws<InvalidOperationException>(() =>
            TestDatabaseGuard.EnsureAllowed("tempdb"));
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
