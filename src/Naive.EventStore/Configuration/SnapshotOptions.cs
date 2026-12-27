using Microsoft.Extensions.Logging;

namespace Naive.EventStore.Configuration;

public sealed class SnapshotOptions
{
    /// <summary>Controls diagnostics for recoverable snapshot failures.</summary>
    public LogLevel LogLevel { get; set; } = LogLevel.Warning;
}
