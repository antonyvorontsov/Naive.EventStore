using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Naive.EventStore.IntegrationTests.Infrastructure;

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
