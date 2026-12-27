using RefLab.Infrastructure.Deployment.Server;

namespace RefLab.Infrastructure.Tests.Deployment.Server;

/// <summary>
/// The control of the instance of SQL Server on the machine.
/// </summary>
/// <remarks>
/// <para>
/// The service of the instance is restarted after the role has written its
/// settings, because the engine reads them at its start-up. A service that
/// cannot be stopped is therefore a refusal, and not a step that reports
/// itself as carried out.
/// </para>
/// <para>
/// The tests below prove the sequence of the commands, and not only that no
/// exception was thrown: a restart that stopped the service and never
/// started it again would leave the laboratory with an engine that is not
/// running, and the test that only watched for an exception would not have
/// noticed.
/// </para>
/// </remarks>
public sealed class WindowsSqlInstanceControlTests
{
    [Fact]
    public void A_service_that_cannot_be_stopped_is_refused()
    {
        var control = new WindowsSqlInstanceControl(new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("stop", StringComparison.Ordinal)
                    ? new WindowsCommandResult(5, string.Empty, "access denied")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        });

        var exception = Assert.Throws<InvalidOperationException>(() => control.RestartService("MSSQL$REFLAB"));

        Assert.Contains("could not be stopped", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_service_that_was_not_running_is_restarted()
    {
        var runner = new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("stop", StringComparison.Ordinal)
                    ? new WindowsCommandResult(1062, string.Empty, "the service is not started")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        };

        var control = new WindowsSqlInstanceControl(runner);

        control.RestartService("MSSQL$REFLAB");

        // The service was stopped and then started again. A restart that
        // stopped the service and never started it would leave the laboratory
        // with an engine that is not running.
        Assert.Equal(2, runner.Commands.Count);

        Assert.Equal("sc", runner.Commands[0].FileName);
        Assert.Contains("stop", runner.Commands[0].Arguments, StringComparison.Ordinal);
        Assert.Contains("MSSQL$REFLAB", runner.Commands[0].Arguments, StringComparison.Ordinal);

        Assert.Equal("sc", runner.Commands[1].FileName);
        Assert.Contains("start", runner.Commands[1].Arguments, StringComparison.Ordinal);
        Assert.Contains("MSSQL$REFLAB", runner.Commands[1].Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void A_service_that_is_already_running_is_not_a_refusal()
    {
        var runner = new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("start", StringComparison.Ordinal)
                    ? new WindowsCommandResult(1056, string.Empty, "the service is already running")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        };

        var control = new WindowsSqlInstanceControl(runner);

        control.StartService("MSSQL$REFLAB");

        // The start was attempted, and the answer of the service control
        // manager — the service is already running — was not treated as a
        // refusal.
        var command = Assert.Single(runner.Commands);

        Assert.Equal("sc", command.FileName);
        Assert.Contains("start", command.Arguments, StringComparison.Ordinal);
        Assert.Contains("MSSQL$REFLAB", command.Arguments, StringComparison.Ordinal);
    }

    [Fact]
    public void A_service_that_cannot_be_started_is_refused()
    {
        var control = new WindowsSqlInstanceControl(new ScriptedRunner
        {
            OnCommand = (fileName, arguments) =>
                arguments.Contains("start", StringComparison.Ordinal)
                    ? new WindowsCommandResult(5, string.Empty, "access denied")
                    : new WindowsCommandResult(0, string.Empty, string.Empty),
        });

        var exception = Assert.Throws<InvalidOperationException>(() => control.StartService("MSSQL$REFLAB"));

        Assert.Contains("could not be started", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A runner that answers what the test says it should, and remembers
    /// what it was asked.
    /// </summary>
    private sealed class ScriptedRunner : IWindowsCommandRunner
    {
        public Func<string, string, WindowsCommandResult>? OnCommand { get; set; }

        /// <summary>The commands the runner was asked to run, in order.</summary>
        public List<(string FileName, string Arguments)> Commands { get; } = new();

        public WindowsCommandResult Run(string fileName, string arguments, TimeSpan timeout)
        {
            Commands.Add((fileName, arguments));

            return OnCommand?.Invoke(fileName, arguments) ?? new WindowsCommandResult(0, string.Empty, string.Empty);
        }
    }
}
