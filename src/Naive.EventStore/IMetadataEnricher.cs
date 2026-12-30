using System.Collections.Generic;

namespace Naive.EventStore;

public interface IMetadataEnricher
{
    /// <summary>Assign values by key. Later enrichers see and may replace earlier values.</summary>
    void Enrich(IDictionary<string, string> metadata);
}
