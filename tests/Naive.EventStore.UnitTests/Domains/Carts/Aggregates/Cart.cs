using Naive.EventStore.UnitTests.Domains.Carts.Events;

namespace Naive.EventStore.UnitTests.Domains.Carts.Aggregates;

internal sealed class Cart : Aggregate<int>
{
    protected override void When(DomainEvent @event) => Id = ((Created)@event).CartId;
}
