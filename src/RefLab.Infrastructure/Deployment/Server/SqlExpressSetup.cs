namespace RefLab.Infrastructure.Deployment.Server;

/// <summary>
/// The unattended installation of SQL Server Express 2022.
/// </summary>
/// <remarks>
/// <para>
/// The arguments below are the documented unattended parameters of the
/// product: the database engine, the instance named <c>REFLAB</c>, TCP/IP
/// and Named Pipes enabled, the browser starting automatically, and the
/// acceptance of the licence terms that an unattended installation has to
/// carry.
/// </para>
/// <para>
/// <b>The command line carries no password.</b> The owner approved (decision
/// 21.14) that the SQL administration credential is generated, shown once and
/// never written anywhere — and an unattended command line that carried a
/// password would put it where any process on the machine could read it. The
/// engine is therefore installed in Windows authentication mode, the role
/// switches the instance to mixed mode afterwards, and the generated SQL
/// administration login is created by the role itself with the engine's own
/// "the password must be changed at the first use" flag. The end state is the
/// state the requirement asks for — an instance that accepts SQL
/// authentication, administered by a credential that exists in no file and in
/// no log — and it is reached without a password ever crossing a command
/// line.
/// </para>
/// <para>
/// The update check is switched off as well, so that an installation on a
/// machine with no internet connection does not stop and wait for it.
/// </para>
/// </remarks>
public static class SqlExpressSetup
{
    /// <summary>The name of the setup program of the media.</summary>
    public const string SetupProgramName = "setup.exe";

    /// <summary>The features the installation carries.</summary>
    /// <remarks>
    /// <para>
    /// The media that the package carries is the core media of SQL Server
    /// 2022 Express, and the only feature it can install is the database
    /// engine itself. The value that was here before, <c>SQLEngine,RS,Tools</c>,
    /// asked for two things that the media does not carry: the reporting
    /// services (<c>RS</c>) ship with the "Express with Advanced Services"
    /// package, and the management tools (<c>Tools</c>) are not a value the
    /// <c>/FEATURES</c> parameter of the product accepts at all — the
    /// documented values are <c>SQLEngine</c>, <c>Replication</c>,
    /// <c>FullText</c>, <c>RS</c>, <c>AS</c>, <c>IS</c>, <c>SDK</c> and the
    /// rest, and <c>Tools</c> is not among them.
    /// </para>
    /// <para>
    /// The laboratory reports its own documents with QuestPDF (decision 21.10
    /// and decision 4 of the release strategy), so nothing of the reporting
    /// services is used, and the management tools are of no use to the
    /// installation itself, which drives the engine through its own
    /// unattended command line.
    /// </para>
    /// </remarks>
    public const string Features = "SQLEngine";

    /// <summary>
    /// The arguments of the unattended installation.
    /// </summary>
    /// <param name="options">The options of the role.</param>
    /// <returns>The arguments of the setup program.</returns>
    public static string UnattendedArguments(ServerInstallationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return string.Join(
            " ",
            "/Q",
            "/ACTION=Install",
            "/FEATURES=" + Features,
            "/INSTANCENAME=" + options.Instance,
            "/SQLSVCACCOUNT=\"" + options.ServiceAccount + "\"",
            "/SQLSYSADMINACCOUNTS=\"BUILTIN\\Administrators\"",
            "/TCPENABLED=1",
            "/NPENABLED=1",
            "/SQLSVCSTARTUPTYPE=Automatic",
            "/BROWSERSVCSTARTUPTYPE=Automatic",
            "/AGTSVCSTARTUPTYPE=Disabled",
            "/SQLTELSVCSTARTUPTYPE=Disabled",
            "/SQLSVCINSTANTFILEINIT=True",
            "/UPDATEENABLED=False",
            "/IACCEPTSQLSERVERLICENSETERMS",
            "/SUPPRESSPRIVACYSTATEMENTNOTICE");
    }

    /// <summary>
    /// The path of the setup program of the media.
    /// </summary>
    /// <param name="mediaPath">The folder the media was unpacked into.</param>
    /// <returns>The path of the setup program.</returns>
    public static string SetupProgramOf(string mediaPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mediaPath);

        return Path.Combine(mediaPath, SetupProgramName);
    }
}
