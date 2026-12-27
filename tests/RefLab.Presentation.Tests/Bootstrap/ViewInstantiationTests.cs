using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RefLab.Application.Abstractions;
using RefLab.Infrastructure.Configuration;
using RefLab.Infrastructure.Session;
using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Navigation;
using RefLab.Presentation.Tests.Fakes;
using Xunit;

namespace RefLab.Presentation.Tests.Bootstrap;

/// <summary>
/// Every registered view is created, and no XAML binding error is produced.
/// </summary>
/// <remarks>
/// <para>
/// The suite of the presentation layer proves the behaviour of the view
/// models. The views themselves — the XAML that the laboratory is drawn with
/// — were never created by a test, so a binding that names a property that
/// does not exist, or a resource that the dictionary does not carry, reached
/// the laboratory without a single test noticing.
/// </para>
/// <para>
/// The test below creates every view of the registry, on a thread of its own
/// with a dispatcher of its own, and listens to the trace of the binding of
/// WPF while it does so. The test runs on the machine of the laboratory,
/// where the WPF runtime is present; on the build agent it is compiled but
/// it cannot run, because the build agent has no Windows desktop runtime.
/// </para>
/// </remarks>
[Collection("Presentation")]
public sealed class ViewInstantiationTests
{
    /// <summary>
    /// Every registered view is created without a binding error.
    /// </summary>
    [Fact]
    public void Every_registered_view_is_created_without_a_binding_error()
    {
        var errors = RunOnDispatcher(() =>
        {
            var captured = new List<string>();

            void OnBindingError(string message)
            {
                captured.Add(message);
            }

            PresentationTraceSources.Refresh();

            PresentationTraceSources.DataBindingSource.Listeners.Add(new BindingErrorListener(OnBindingError));

            try
            {
                if (System.Windows.Application.Current is null)
                {
                    var application = new RefLab.Presentation.App();
                    application.InitializeComponent();
                }

                TestDictionary.Register();

                var services = new ServiceCollection();
                services.AddSingleton<IMediator>(StubMediator.Immediate(_ => null));
                services.AddSingleton<SessionCurrentUser>();
                services.AddSingleton<ICurrentUser>(sp => sp.GetRequiredService<SessionCurrentUser>());
                services.AddSingleton(new WorkstationDatabase("RefLab", "(local)"));
                services.AddSingleton(new WorkstationConfiguration());
                services.AddSingleton(new WorkstationPaths("diagnostic.log", "workstation.json"));
                services.AddPresentationLayer();

                using var provider = services.BuildServiceProvider();

                foreach (var pair in ScreenRegistry.ViewTypes)
                {
                    var viewType = pair.Value;

                    var view = (FrameworkElement)provider.GetRequiredService(viewType);

                    Assert.NotNull(view);

                    // The view is measured and arranged, so that the bindings
                    // of the template and of the data context are evaluated.
                    view.Measure(new Size(1920, 1080));
                    view.Arrange(new Rect(0, 0, 1920, 1080));

                    // The visual tree of the view is built, so that every
                    // element of the XAML is created.
                    var rendered = Render(view);

                    Assert.True(rendered > 0);
                }

                return captured;
            }
            finally
            {
                PresentationTraceSources.DataBindingSource.Listeners.Clear();
            }
        });

        // The trace of the binding carries no error. A binding that names a
        // property that does not exist is reported here, and so is a
        // resource that the dictionary does not carry.
        Assert.True(
            errors.Count == 0,
            "The views produced " + errors.Count + " binding error(s): " + string.Join(" | ", errors));
    }

    /// <summary>
    /// The manifest of the application declares the per-monitor awareness of
    /// the resolution.
    /// </summary>
    /// <remarks>
    /// A workstation of the laboratory is very often a laptop with an
    /// external monitor of a different scale. Without the declaration the
    /// application is system-DPI aware, and the interface is blurred and
    /// clipped on the monitor of the other scale.
    /// </remarks>
    [Fact]
    public void The_manifest_declares_the_per_monitor_awareness_of_the_resolution()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "app.manifest");

        // The manifest is copied next to the assembly by the build.
        var candidates = new[]
        {
            manifest,
            Path.Combine(AppContext.BaseDirectory, "RefLab.Presentation.manifest"),
            Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..",
                "src", "RefLab.Presentation", "app.manifest")),
        };

        var path = candidates.FirstOrDefault(File.Exists);

        Assert.NotNull(path);

        var text = File.ReadAllText(path!);

        Assert.Contains("PerMonitorV2", text, StringComparison.Ordinal);
        Assert.Contains("dpiAwareness", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// Builds the visual tree of the view.
    /// </summary>
    /// <param name="element">The view.</param>
    /// <returns>The number of the visual elements of the view.</returns>
    private static int Render(FrameworkElement element)
    {
        element.UpdateLayout();

        var count = 0;

        var queue = new Queue<DependencyObject>();

        queue.Enqueue(element);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            count++;

            var children = LogicalTreeHelper.GetChildren(current);

            foreach (var child in children)
            {
                if (child is DependencyObject dependency)
                {
                    queue.Enqueue(dependency);
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Runs the action on a thread that carries a dispatcher of its own.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="action">The action to run.</param>
    /// <returns>The result of the action.</returns>
    /// <remarks>
    /// A WPF element belongs to the thread that created it, and the thread
    /// that owns a dispatcher may only create one. The action therefore runs
    /// on a thread of its own, which is shut down when the action is done.
    /// </remarks>
    private static T RunOnDispatcher<T>(Func<T> action)
    {
        var result = default(T)!;
        var failure = default(Exception);

        var thread = new Thread(() =>
        {
            try
            {
                result = action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);

        thread.Start();

        if (!thread.Join(TimeSpan.FromMinutes(2)))
        {
            throw new TimeoutException("The view was not created within two minutes.");
        }

        if (failure is not null)
        {
            throw failure;
        }

        return result;
    }

    /// <summary>
    /// A listener of the trace of the binding of WPF.
    /// </summary>
    private sealed class BindingErrorListener : TraceListener
    {
        private readonly Action<string> _onError;

        public BindingErrorListener(Action<string> onError)
        {
            _onError = onError;
        }

        public override void Write(string? message)
        {
        }

        public override void WriteLine(string? message)
        {
        }

        public override void TraceEvent(
            TraceEventCache? eventCache,
            string source,
            TraceEventType eventType,
            int id,
            string? message)
        {
            if (eventType == TraceEventType.Warning || eventType == TraceEventType.Error)
            {
                _onError(message ?? string.Empty);
            }
        }
    }
}
