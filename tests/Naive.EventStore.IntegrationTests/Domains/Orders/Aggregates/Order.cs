using System;
using Naive.EventStore.IntegrationTests.Domains.Orders.Events;

namespace Naive.EventStore.IntegrationTests.Domains.Orders.Aggregates;

internal sealed class Order : Aggregate<Guid>
{
    public void Create(Guid id) => Apply(new OrderCreated(id));

    protected override void When(DomainEvent @event) => Handle((dynamic)@event);

    private void Handle(OrderCreated created) => Id = created.Id;
    private void Handle(DomainEvent unknown) => throw new InvalidOperationException(unknown.GetType().Name);
}
