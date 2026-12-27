using System;

namespace Naive.EventStore.IntegrationTests.Infrastructure.Parameters;

internal sealed class SeedStreamParameters(StreamId streamId, DateTime created)
{
    public string StreamId { get; } = streamId.Value;
    public DateTime Created { get; } = created;
}
