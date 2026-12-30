using System.Collections.Generic;

namespace Naive.EventStore.UnitTests.Infrastructure.Enrichers;

internal sealed class Enricher : IMetadataEnricher
{
    public void Enrich(IDictionary<string, string> metadata) => metadata["key"] = "value";
}
