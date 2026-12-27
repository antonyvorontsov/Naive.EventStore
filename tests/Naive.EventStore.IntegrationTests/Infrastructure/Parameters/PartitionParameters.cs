
namespace Naive.EventStore.IntegrationTests.Infrastructure.Parameters;

internal sealed class PartitionParameters(StreamId streamId)
{
    public string StreamId { get; } = streamId.Value;
}
