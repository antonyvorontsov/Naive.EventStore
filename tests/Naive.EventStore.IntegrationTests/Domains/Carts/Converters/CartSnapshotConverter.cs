using System;
using System.Text.Json;
using Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Converters;

internal sealed class CartSnapshotConverter : ISnapshotConverter<Cart>
{
    private sealed record State(Guid Id, int Total);

    public string Serialize(Cart aggregate) =>
        JsonSerializer.Serialize(new State(aggregate.Id, aggregate.Total));

    public Cart? Deserialize(string data)
    {
        var state = JsonSerializer.Deserialize<State>(data);
        return state is null ? null : Cart.RestoreSnapshot(state.Id, state.Total);
    }
}
