using System;
using Naive.EventStore.IntegrationTests.Domains.Carts.Events;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Aggregates;

internal sealed class Cart : Aggregate<Guid>
{
    public int Total { get; private set; }
    public int ReplayCount { get; private set; }

    public void Add(Guid id, int amount) => Apply(new ItemAddedToCart(id, amount));

    protected override void When(DomainEvent @event)
    {
        var added = (ItemAddedToCart)@event;
        Id = added.Id;
        Total += added.Amount;
        ReplayCount++;
    }

    public static Cart RestoreSnapshot(Guid id, int total) => new() { Id = id, Total = total };
}
