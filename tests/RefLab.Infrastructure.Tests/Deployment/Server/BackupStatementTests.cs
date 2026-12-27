using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The statements of the backup of the laboratory database.
/// </summary>
/// <remarks>
/// <para>
/// The backup of the laboratory is what the laboratory falls back on when
/// something goes wrong, and the statement that takes it is therefore worth
/// proving on its own: the build agent has no SQL Server to take a backup
/// on, and the statement is the part that decides whether the backup it
/// takes can be restored.
/// </para>
/// <para>
/// Three properties of the statement are proved below: the backup carries
/// a checksum of every page it writes, the backup is not compressed because
/// SQL Server Express refuses compression, and the backup of a differential
/// is distinguished from the backup of a full one.
/// </para>
/// </remarks>
public sealed class BackupStatementTests
{
    [Fact]
    public void The_full_backup_carries_a_checksum_of_every_page()
    {
        var statement = SqlLaboratoryMaintenance.BackupStatement("RefLab", "/backups/full.bak");

        // The checksum is what makes a backup that was taken a backup that
        // can be restored: without it, a page that was written to disk with a
        // fault is written to the backup file as well.
        Assert.Contains("CHECKSUM", statement, StringComparison.Ordinal);

        // The statement writes the backup of the named database to the named
        // file.
        Assert.Contains("BACKUP DATABASE [RefLab]", statement, StringComparison.Ordinal);
        Assert.Contains("/backups/full.bak", statement, StringComparison.Ordinal);

        // The statistics are reported while the backup is taken.
        Assert.Contains("STATS = 10", statement, StringComparison.Ordinal);
    }

    [Fact]
    public void The_backup_is_not_compressed()
    {
        var statement = SqlLaboratoryMaintenance.BackupStatement("RefLab", "/backups/full.bak");

        // SQL Server Express refuses the compression of a backup, and the
        // deployment runbook says so.
        Assert.DoesNotContain("COMPRESSION", statement, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_differential_backup_is_distinguished_from_the_full_one()
    {
        var full = SqlLaboratoryMaintenance.BackupStatement("RefLab", "/backups/full.bak");
        var differential = SqlLaboratoryMaintenance.DifferentialBackupStatement("RefLab", "/backups/diff.bak");

        Assert.Contains("DIFFERENTIAL", differential, StringComparison.Ordinal);
        Assert.DoesNotContain("DIFFERENTIAL", full, StringComparison.Ordinal);

        // Both carry a checksum, and neither is compressed.
        Assert.Contains("CHECKSUM", differential, StringComparison.Ordinal);
        Assert.DoesNotContain("COMPRESSION", differential, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_name_of_the_database_and_the_path_of_the_file_are_escaped()
    {
        var statement = SqlLaboratoryMaintenance.BackupStatement(
            "RefLab]; DROP DATABASE [RefLab",
            "/backups/it's here.bak");

        // The bracket of the name of the database is doubled, so that the
        // name cannot end the identifier of the database.
        Assert.Contains("RefLab]]; DROP DATABASE [RefLab]", statement, StringComparison.Ordinal);

        // The quote of the path of the file is doubled, so that the path
        // cannot end the literal.
        Assert.Contains("it''s here.bak", statement, StringComparison.Ordinal);
    }

    [Fact]
    public void A_backup_that_is_not_named_is_refused()
    {
        Assert.Throws<ArgumentException>(() =>
            SqlLaboratoryMaintenance.BackupStatement("RefLab", "  "));

        Assert.Throws<ArgumentException>(() =>
            SqlLaboratoryMaintenance.BackupStatement("  ", "/backups/full.bak"));
    }
}
