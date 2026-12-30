using System.Collections.Generic;

namespace Naive.EventStore.IntegrationTests.Infrastructure.Enrichers;

internal sealed class SecondEnricher : IMetadataEnricher
{
    public const string ActorSuffix = "-second";

    public void Enrich(IDictionary<string, string> metadata) => metadata[FirstEnricher.ActorKey] += ActorSuffix;
}
