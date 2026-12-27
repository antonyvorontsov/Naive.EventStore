using Microsoft.Extensions.Logging;

namespace Naive.EventStore;

public sealed class SnapshotOptions
{
    /// <summary>Controls diagnostics for recoverable snapshot failures.</summary>
    public LogLevel LogLevel { get; set; } = LogLevel.Warning;
}
