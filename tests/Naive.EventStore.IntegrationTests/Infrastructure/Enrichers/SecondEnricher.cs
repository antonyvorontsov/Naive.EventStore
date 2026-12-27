using System.Collections.Generic;

namespace Naive.EventStore.IntegrationTests.Infrastructure.Enrichers;

internal sealed class SecondEnricher : IMetadataEnricher
{
    public void Enrich(IDictionary<string, string> metadata) => metadata["actor"] += "-second";
}
