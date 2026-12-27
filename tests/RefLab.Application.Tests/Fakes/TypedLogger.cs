using Microsoft.Extensions.Logging;

namespace RefLab.Application.Tests.Fakes;

/// <summary>
/// A logger of a named category, over a logger that is not named.
/// </summary>
/// <typeparam name="T">The category the logger writes under.</typeparam>
/// <remarks>
/// The provider of the suite hands out a logger that is not named, and the
/// handlers of the application ask for a logger that is named after their own
/// type. The two are joined here, so that a test can hand a handler the
/// logger it asks for without the provider having to know about the type.
/// </remarks>
public sealed class TypedLogger<T> : ILogger<T>
{
    private readonly ILogger _inner;

    /// <summary>Initialises a new logger.</summary>
    /// <param name="inner">The logger the entries are written to.</param>
    public TypedLogger(ILogger inner)
    {
        _inner = inner;
    }

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => _inner.BeginScope(state);

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => _inner.IsEnabled(logLevel);

    /// <inheritdoc />
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        _inner.Log(logLevel, eventId, state, exception, formatter);
    }
}
