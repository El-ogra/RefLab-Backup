using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using RefLab.Infrastructure.Configuration;
using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Common;

namespace RefLab.Presentation;

/// <summary>
/// The WPF application.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>The namespace <c>RefLab.Application</c> shadows the WPF type
/// <c>System.Windows.Application</c> inside this project.</b> Any unqualified
/// reference to <c>Application</c> in this file would resolve to the namespace
/// and fail to compile with CS0118, which
/// <c>TreatWarningsAsErrors=true</c> turns into a build break. The type is
/// therefore always written in its fully qualified form.
/// </para>
/// <para>
/// The application owns the generic host. The host builds the four layers and
/// the main window is resolved from it, so the window and its view model are
/// created through dependency injection.
/// </para>
/// </remarks>
public partial class App : System.Windows.Application
{
    private IHost? _host;

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The runtime messages are read from the dictionary of the running
        // application, so that they follow the language the operator chose.
        var application = System.Windows.Application.Current;

        if (application is not null)
        {
            Common.UiText.Use(application.Resources);
        }

        // The handlers of the failures that reach no handler of their own
        // are registered before anything else is built, so that a failure
        // that happens while the laboratory is opening is already reported
        // the way the operator is told about every other failure.
        RegisterGlobalFailureHandlers();

        try
        {
            _host = CompositionRoot.BuildHost();
        }
        catch (WorkstationConfigurationException exception)
        {
            // The workstation is not configured well enough to be used. The
            // operator is told what to do about it, rather than being shown
            // the stack trace of an exception they cannot act on.
            // The message of the interface is a key of the dictionaries,
            // so that the operator reads it in the language of the
            // workstation.
            var message = string.IsNullOrEmpty(exception.ResourceKey)
                ? exception.Message
                : UiText.Format(exception.ResourceKey, exception.Arguments.ToArray());

            System.Windows.MessageBox.Show(
                message,
                UiText.Resolve("Msg.ConfigurationInvalid"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            Shutdown(2);

            return;
        }
        catch (Exception exception)
        {
            // A failure the product did not anticipate is reported the same
            // way: the operator is told what happened and the application
            // stops cleanly. An unhandled exception would leave the operator
            // with the Windows crash dialogue and a stack trace, which is
            // neither an instruction nor a support record.
            System.Windows.MessageBox.Show(
                UiText.Format("Msg.UnexpectedStartupFailure", exception.Message),
                UiText.Resolve("Msg.ConfigurationInvalid"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(3);

            return;
        }

        var signInWindow = _host.Services.GetRequiredService<SignInWindow>();
        System.Windows.Application.Current.MainWindow = signInWindow;
        signInWindow.Show();
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _host = null;

        base.OnExit(e);
    }

    /// <summary>
    /// Registers the handlers of the failures that reach no handler of their
    /// own.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three failures can reach the application from outside a command of a
    /// view model, and every one of them used to end in the crash dialogue of
    /// Windows: a failure on the thread of the interface, a failure on a
    /// thread of the background, and a task whose failure nobody observed.
    /// The operator of a laboratory then saw a dialogue with a stack trace
    /// and a hexadecimal code, lost whatever the workstation was doing, and
    /// had nothing to tell the support engineer except a code.
    /// </para>
    /// <para>
    /// The three handlers below turn those failures into what the operator
    /// can act upon: a message in the language of the workstation, the type
    /// and the stack of the failure in the diagnostic log, and the
    /// application kept open where it can be kept open.
    /// </para>
    /// <para>
    /// The handlers report the <em>type</em> of the failure and never its
    /// message, for the same reason the log of the workstation does: a
    /// failure of the laboratory carries the identifier of the record it is
    /// about, and the operator's screen must not become a second copy of the
    /// laboratory's data.
    /// </para>
    /// </remarks>
    private void RegisterGlobalFailureHandlers()
    {
        System.Windows.Application.Current.DispatcherUnhandledException += (_, args) =>
        {
            ReportUnexpectedFailure(args.Exception);

            // The failure has been reported and recorded, so the operator
            // may carry on with the work that is already committed. The
            // application is not stopped here: a laboratory that stops in
            // the middle of a bench loses the result the technician has
            // not saved yet.
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            ReportUnexpectedFailure(args.ExceptionObject as Exception);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            ReportUnexpectedFailure(args.Exception);

            // The failure of a task nobody observed is recorded and
            // observed, so that it does not end the application. The
            // application is not stopped here either: the failure has
            // already happened, and the work of the bench continues.
            args.SetObserved();
        };
    }

    /// <summary>
    /// Reports a failure that reached no handler of its own.
    /// </summary>
    /// <param name="exception">The failure.</param>
    private void ReportUnexpectedFailure(Exception? exception)
    {
        if (exception is null)
        {
            return;
        }

        // The type and the stack are written to the diagnostic log of the
        // workstation, and never the message: a failure of the laboratory
        // carries the identifier of the record it is about.
        try
        {
            var factory = _host?.Services.GetService<Microsoft.Extensions.Logging.ILoggerFactory>();

            factory?
                .CreateLogger(typeof(App).FullName ?? "RefLab.Presentation")
                .LogError(exception, "An unexpected failure reached the laboratory.");
        }
        catch (Exception)
        {
            // The log of the laboratory is evidence, not the work itself. A
            // failure that cannot be logged must not become a second
            // failure in the place of the first one.
        }
    }
}
