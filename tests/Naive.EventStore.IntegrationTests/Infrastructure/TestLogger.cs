using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

// The test injects its own levels list to verify the severity of snapshot read and write failures.
// With LogLevel.None, the list must stay empty.
internal sealed class TestLogger<T>(List<LogLevel> levels) : ILogger<T>
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) => levels.Add(logLevel);
}
