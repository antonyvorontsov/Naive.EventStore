using System.Collections.Generic;

namespace Naive.EventStore.IntegrationTests.Infrastructure.Enrichers;

internal sealed class FirstEnricher : IMetadataEnricher
{
    public const string ActorKey = "actor";
    public const string ActorName = "first";

    public int Calls { get; private set; }
    public void Enrich(IDictionary<string, string> metadata)
    {
        Calls++;
        metadata[ActorKey] = ActorName;
    }
}
