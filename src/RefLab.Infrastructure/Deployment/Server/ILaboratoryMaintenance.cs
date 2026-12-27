namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The maintenance of the laboratory database that an upgrade needs.
/// </summary>
/// <remarks>
/// <para>
/// An upgrade takes a backup of the laboratory database, proves that the
/// backup can be read, and runs the reconciliation reports of the laboratory
/// before it applies the migrations that create the unique indexes. All of
/// that is behind this seam, so that the order of the upgrade and its
/// refusals can be exercised on a build agent that has no SQL Server.
/// </para>
/// </remarks>
public interface ILaboratoryMaintenance
{
    /// <summary>
    /// Takes a backup of the laboratory database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="path">The path of the backup file.</param>
    /// <returns><see langword="true"/> when the backup was taken.</returns>
    bool Backup(string database, string path);

    /// <summary>
    /// Proves that a backup can be read.
    /// </summary>
    /// <param name="path">The path of the backup file.</param>
    /// <returns><see langword="true"/> when the backup is valid.</returns>
    bool VerifyBackup(string path);

    /// <summary>
    /// Takes a differential backup of the laboratory database.
    /// </summary>
    /// <param name="database">The name of the database.</param>
    /// <param name="path">The path of the backup file.</param>
    /// <returns><see langword="true"/> when the backup was taken.</returns>
    /// <remarks>
    /// The differential backup carries the pages that changed since the last
    /// full backup. Together with the full backup it is what the laboratory
    /// restores, so that the point it is restored to is four hours old at the
    /// worst (decision 5 of the release strategy).
    /// </remarks>
    bool BackupDifferential(string database, string path);

    /// <summary>
    /// Restores a backup into an isolated database and proves that the
    /// restored copy is sound.
    /// </summary>
    /// <param name="backupPath">The path of the backup file.</param>
    /// <param name="verificationDatabase">
    /// The name of the database the backup is restored into. The name must
    /// not be the name of a live laboratory, and the method refuses a name
    /// that carries one.
    /// </param>
    /// <returns><see langword="true"/> when the backup restored and the restored copy is sound.</returns>
    /// <remarks>
    /// <para>
    /// <c>RESTORE VERIFYONLY</c> proves that the backup can be read. It does
    /// not prove that the backup can be restored: a backup whose pages are
    /// sound can still fail to restore, and the laboratory finds that out
    /// on the day it needs the backup.
    /// </para>
    /// <para>
    /// The method therefore restores the backup into a database of its own,
    /// checks the restored copy with <c>DBCC CHECKDB</c>, and drops it
    /// again. The live laboratory is never touched, and the database the
    /// backup is restored into must carry a name that cannot be that of a
    /// laboratory.
    /// </para>
    /// </remarks>
    bool VerifyByTestRestore(string backupPath, string verificationDatabase);

    /// <summary>
    /// Runs the reconciliation reports of the laboratory.
    /// </summary>
    /// <param name="folder">The folder the reports live in.</param>
    /// <returns>What every report found.</returns>
    IReadOnlyList<ReconciliationFinding> RunReconciliationReports(string folder);
}

/// <summary>
/// What one reconciliation report found.
/// </summary>
/// <param name="Report">The name of the report.</param>
/// <param name="Rows">The rows the report returned.</param>
/// <param name="Detail">What the report says, in plain words.</param>
public sealed record ReconciliationFinding(string Report, int Rows, string Detail)
{
    /// <summary>Whether the report found rows that would stop an index.</summary>
    public bool FoundDuplicates => Rows > 0;
}
