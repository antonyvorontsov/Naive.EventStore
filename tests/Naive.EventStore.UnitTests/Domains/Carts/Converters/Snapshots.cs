using System;
using Naive.EventStore.UnitTests.Domains.Carts.Aggregates;

namespace Naive.EventStore.UnitTests.Domains.Carts.Converters;

internal sealed class Snapshots : ISnapshotConverter<Cart>
{
    public string Serialize(Cart aggregate) => throw new NotSupportedException();
    public Cart? Deserialize(string data) => throw new NotSupportedException();
}
