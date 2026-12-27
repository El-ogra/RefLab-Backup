using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The unattended installation of SQL Server Express 2022.
/// </summary>
/// <remarks>
/// The arguments of the unattended installation are the documented
/// parameters of the product, and they are checked here because a wrong
/// argument is a failure of the installation of a laboratory that can only be
/// found on the machine of the laboratory.
/// </remarks>
public sealed class SqlExpressSetupTests
{
    [Fact]
    public void The_installation_is_unattended_and_carries_the_documented_parameters()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        Assert.Contains("/Q", arguments, StringComparison.Ordinal);
        Assert.Contains("/ACTION=Install", arguments, StringComparison.Ordinal);
        Assert.Contains("/FEATURES=SQLEngine", arguments, StringComparison.Ordinal);
        Assert.Contains("/INSTANCENAME=REFLAB", arguments, StringComparison.Ordinal);
        Assert.Contains("/TCPENABLED=1", arguments, StringComparison.Ordinal);
        Assert.Contains("/NPENABLED=1", arguments, StringComparison.Ordinal);
        Assert.Contains("/BROWSERSVCSTARTUPTYPE=Automatic", arguments, StringComparison.Ordinal);
        Assert.Contains("/IACCEPTSQLSERVERLICENSETERMS", arguments, StringComparison.Ordinal);
    }

    /// <summary>
    /// The command line of the installation carries no credential.
    /// </summary>
    /// <remarks>
    /// The owner approved (decision 21.14) that the SQL administration
    /// credential is generated, shown once and written nowhere. An unattended
    /// command line that carried a password would put it where every process
    /// of the machine could read it, and the engine is therefore installed in
    /// Windows authentication mode and switched to mixed mode by the role
    /// afterwards.
    /// </remarks>
    [Fact]
    public void The_command_line_of_the_installation_carries_no_credential()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        Assert.DoesNotContain("SAPWD", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PWD", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SECURITYMODE", arguments, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", arguments, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The installation reaches no outside service.
    /// </summary>
    [Fact]
    public void The_installation_asks_no_outside_service_for_anything()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        // The update check of the product is switched off, so that the
        // installation on a machine with no internet connection does not stop
        // and wait for it.
        Assert.Contains("/UPDATEENABLED=False", arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void The_setup_program_is_found_in_the_media()
    {
        var path = SqlExpressSetup.SetupProgramOf("/media/SQLExpress2022");

        Assert.EndsWith("setup.exe", path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The installation asks the media for the database engine and for
    /// nothing else.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The value of the <c>/FEATURES</c> parameter used to be
    /// <c>SQLEngine,RS,Tools</c>. The media that the offline package carries
    /// is the core media of SQL Server 2022 Express, and it carries the
    /// database engine only:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// The reporting services (<c>RS</c>) ship with the "Express with
    /// Advanced Services" package, and the core media does not carry them,
    /// so the setup program refuses the request.
    /// </item>
    /// <item>
    /// The management tools are not a value that the <c>/FEATURES</c>
    /// parameter of the product accepts at all. The documented values are
    /// <c>SQLEngine</c>, <c>Replication</c>, <c>FullText</c>, <c>RS</c>,
    /// <c>AS</c>, <c>IS</c>, <c>SDK</c> and the rest; <c>Tools</c> is not
    /// among them.
    /// </item>
    /// </list>
    /// <para>
    /// The laboratory reports its documents with QuestPDF and administers
    /// the engine through its own unattended command line, so it needs the
    /// database engine and nothing else. The test below therefore fails if a
    /// feature that the media does not carry is asked for again.
    /// </para>
    /// </remarks>
    [Fact]
    public void The_installation_asks_the_core_media_for_the_database_engine_only()
    {
        var arguments = SqlExpressSetup.UnattendedArguments(new ServerInstallationOptions());

        Assert.Equal("SQLEngine", SqlExpressSetup.Features);

        // The reporting services and the management tools are not in the core
        // media of SQL Server 2022 Express.
        Assert.DoesNotContain("RS", SqlExpressSetup.Features, StringComparison.Ordinal);
        Assert.DoesNotContain("Tools", SqlExpressSetup.Features, StringComparison.Ordinal);

        // The value is written as one comma-delimited list, without a space,
        // which is the form the product documents.
        Assert.Contains("/FEATURES=SQLEngine ", arguments + " ", StringComparison.Ordinal);
    }
}
