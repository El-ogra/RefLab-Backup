using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;

namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The maintenance of the laboratory database, over SQL Server.
/// </summary>
/// <remarks>
/// <para>
/// The backup is taken without compression, because SQL Server Express
/// refuses it (the deployment runbook §7.2), and it is verified with
/// <c>RESTORE VERIFYONLY</c> before the upgrade goes on: a backup that has
/// not been verified is a file, not yet a backup.
/// </para>
/// <para>
/// The reconciliation reports are the SQL files of
/// <c>scripts/reconciliation/</c>. They are read and executed as they are,
/// and the rows they return are the duplicates that would stop the unique
/// index from being created.
/// </para>
/// </remarks>
public sealed class SqlLaboratoryMaintenance : ILaboratoryMaintenance
{
    private readonly string _administrationConnectionString;
    private readonly string _laboratoryConnectionString;

    /// <summary>Initialises a new maintenance.</summary>
    /// <param name="administrationConnectionString">
    /// The connection string of the <c>master</c> database of the instance.
    /// </param>
    /// <param name="laboratoryConnectionString">
    /// The connection string of the laboratory database. The reconciliation
    /// reports read the tables of the laboratory, so they are run against the
    /// laboratory and not against <c>master</c>.
    /// </param>
    public SqlLaboratoryMaintenance(string administrationConnectionString, string laboratoryConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(administrationConnectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(laboratoryConnectionString);

        _administrationConnectionString = administrationConnectionString;
        _laboratoryConnectionString = laboratoryConnectionString;
    }

    /// <inheritdoc />
    public bool Backup(string database, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        // The path of the backup is a literal of the statement, because SQL
        // Server does not accept a parameter in BACKUP DATABASE. The path is
        // escaped and it comes from the installation itself, never from the
        // operator.
        // The backup is written with CHECKSUM. Without it the backup of a
        // page that was written to disk with a fault is written to the
        // backup file as well, and the backup then verifies successfully
        // while carrying the very fault it was taken to protect against.
        // With CHECKSUM the engine writes a checksum of every page and
        // refuses the backup of a page that does not match it, so a backup
        // that was taken is a backup that can be restored.
        //
        // The backup is written without COMPRESSION, because SQL Server
        // Express refuses it (the deployment runbook 7.2).
        command.CommandText = BackupStatement(database, path);

        command.ExecuteNonQuery();

        return true;
    }

    /// <summary>
    /// The statement that takes the full backup of a database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="path">The path of the backup file.</param>
    /// <returns>The statement.</returns>
    /// <remarks>
    /// The statement is written out separately so that what the backup
    /// carries can be proved without a server to take it on.
    /// </remarks>
    public static string BackupStatement(string database, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return "BACKUP DATABASE [" + EscapeName(database) + "] TO DISK = N'" + EscapeLiteral(path) +
               "' WITH FORMAT, CHECKSUM, STATS = 10;";
    }

    /// <summary>
    /// The statement that takes the differential backup of a database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="path">The path of the backup file.</param>
    /// <returns>The statement.</returns>
    public static string DifferentialBackupStatement(string database, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return "BACKUP DATABASE [" + EscapeName(database) + "] TO DISK = N'" + EscapeLiteral(path) +
               "' WITH DIFFERENTIAL, FORMAT, CHECKSUM, STATS = 10;";
    }

    /// <inheritdoc />
    public bool BackupDifferential(string database, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(database);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        // The differential backup carries the pages that changed since the
        // last full backup, so that the laboratory can be restored to a
        // point four hours old without the whole database being copied
        // every four hours. It is written with CHECKSUM for the same reason
        // the full backup is, and without COMPRESSION because SQL Server
        // Express refuses it.
        command.CommandText = DifferentialBackupStatement(database, path);

        command.ExecuteNonQuery();

        return true;
    }

    /// <inheritdoc />
    public bool VerifyBackup(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = "RESTORE VERIFYONLY FROM DISK = N'" + EscapeLiteral(path) + "';";

        command.ExecuteNonQuery();

        return true;
    }

    /// <inheritdoc />
    public bool VerifyByTestRestore(string backupPath, string verificationDatabase)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(verificationDatabase);

        // The database the backup is restored into must not be a live one.
        // The names that carry a laboratory are refused, so that a mistake in
        // the arguments of the recovery can never destroy the database of
        // the laboratory itself.
        var forbidden = new[]
        {
            "RefLab", "RefLabDb", "master", "msdb", "model", "tempdb",
        };

        var name = verificationDatabase.Trim();

        var refused = forbidden.Any(candidate =>
            name.Equals(candidate, StringComparison.OrdinalIgnoreCase));

        refused |= name.StartsWith("RefLab_Phase6_", StringComparison.OrdinalIgnoreCase);

        if (refused)
        {
            throw new InvalidOperationException(
                "The backup was not restored, because the name '" + verificationDatabase +
                "' is the name of a live laboratory. The verification restores into a database of its own.");
        }

        using var connection = new SqlConnection(_administrationConnectionString);

        connection.Open();

        // The copy is restored with the recovery, so that the restored
        // database is immediately usable and its pages are checked. The
        // move of the files of the restored database is what keeps the
        // files of the live laboratory out of it.
        var files = new List<(string Logical, string Type, string Physical)>();

        try
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    "RESTORE FILELISTONLY FROM DISK = N'" + EscapeLiteral(backupPath) + "';";

                using var reader = command.ExecuteReader();

                while (reader.Read())
                {
                    var logical = reader.GetString(0);

                    // The type of the file tells the data file from the log
                    // file: "D" is the data, "L" is the log. The extension of
                    // the file the backup was taken from is not used, because
                    // it is the name of the live laboratory's file, and the
                    // extension belongs to the restored copy.
                    var type = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);

                    var physical = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);

                    files.Add((logical, type, physical));
                }
            }

            if (files.Count == 0)
            {
                throw new InvalidOperationException(
                    "The backup '" + backupPath + "' carries no file, so it could not be restored.");
            }

            var folder = Path.Combine(
                Path.GetTempPath(),
                "reflab-restore-" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(folder);

            var moves = new List<string>();

            foreach (var file in files)
            {
                var extension = file.Type.StartsWith("L", StringComparison.OrdinalIgnoreCase)
                    ? ".ldf"
                    : ".mdf";

                var target = Path.Combine(folder, file.Logical + extension);

                moves.Add("MOVE N'" + EscapeLiteral(file.Physical) + "' TO N'" + EscapeLiteral(target) + "'");
            }

            // The files of the restored database are moved into a folder of
            // their own, so that the files of the live laboratory are never
            // the ones the restored copy writes to.
            using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    "RESTORE DATABASE [" + EscapeName(name) + "] FROM DISK = N'" + EscapeLiteral(backupPath) +
                    "' WITH MOVE " + string.Join(", ", moves) + ", REPLACE, CHECKSUM, STATS = 10;";

                command.ExecuteNonQuery();
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText = "DBCC CHECKDB (" + EscapeName(name) + ") WITH NO_INFOMSGS;";

                command.ExecuteNonQuery();
            }

            return true;
        }
        finally
        {
            // The verification copy is dropped whatever the outcome was. A
            // database of the laboratory must never be left behind by a
            // verification that failed.
            try
            {
                using var command = connection.CreateCommand();

                command.CommandText =
                    "IF DB_ID(N'" + EscapeLiteral(name) + "') IS NOT NULL " +
                    "BEGIN " +
                    "ALTER DATABASE [" + EscapeName(name) + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                    "DROP DATABASE [" + EscapeName(name) + "]; " +
                    "END;";

                command.ExecuteNonQuery();
            }
            catch (SqlException)
            {
                // The copy that could not be dropped is a matter of the
                // administrator of the server, and not a matter of the
                // verification that has already reported its own outcome.
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ReconciliationFinding> RunReconciliationReports(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException(
                "The folder of the reconciliation reports was not named, so the laboratory was not changed. "
                + "The reports are the gate of the upgrade: they are run before the migrations that create the "
                + "unique indexes.");
        }

        if (!Directory.Exists(folder))
        {
            throw new InvalidOperationException(
                "The folder of the reconciliation reports '" + folder + "' does not exist, so the laboratory was "
                + "not changed. The reports are the gate of the upgrade: they are run before the migrations that "
                + "create the unique indexes.");
        }

        var findings = new List<ReconciliationFinding>();

        foreach (var file in Directory.EnumerateFiles(folder, "R*.sql", SearchOption.TopDirectoryOnly)
                     .OrderBy(path => path, StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(file);

            // The key of the report is the part of its name before the first
            // underscore: the gate compares the reports that were run with
            // the reports the laboratory carries.
            var key = name.Split('_')[0];

            using var connection = new SqlConnection(_laboratoryConnectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = File.ReadAllText(file);

            var rows = 0;

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    rows++;
                }
            }

            findings.Add(new ReconciliationFinding(
                key,
                rows,
                rows == 0
                    ? "the laboratory holds no duplicate of this kind"
                    : "the laboratory holds " + rows + " row(s) that would stop a unique index from being created"));
        }

        return findings;
    }

    /// <summary>
    /// Escapes a name for use in a statement.
    /// </summary>
    private static string EscapeName(string name) => name.Replace("]", "]]", StringComparison.Ordinal);

    /// <summary>
    /// Escapes a literal for use in a statement.
    /// </summary>
    private static string EscapeLiteral(string value) => value.Replace("'", "''", StringComparison.Ordinal);
}
