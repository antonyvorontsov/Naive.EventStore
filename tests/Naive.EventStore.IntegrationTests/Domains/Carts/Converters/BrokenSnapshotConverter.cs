using System.Text.Json;
using Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Converters;

internal sealed class BrokenSnapshotConverter : ISnapshotConverter<Cart>
{
    public string Serialize(Cart aggregate) => throw new JsonException();
    public Cart Deserialize(string data) => throw new JsonException();
}
