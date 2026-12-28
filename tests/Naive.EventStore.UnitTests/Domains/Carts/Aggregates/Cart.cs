using System;
using Naive.EventStore.UnitTests.Domains.Carts.Events;

namespace Naive.EventStore.UnitTests.Domains.Carts.Aggregates;

internal sealed class Cart : Aggregate<int>
{
    public bool IsDeleted { get; private set; }

    public void Delete()
    {
        if (!IsDeleted)
        {
            Apply(new CartDeleted(Id));
        }
    }

    protected override void When(DomainEvent @event)
    {
        switch (@event)
        {
            case CartCreated created:
                Id = created.CartId;
                break;
            case CartDeleted:
                IsDeleted = true;
                break;
            default:
                throw new InvalidOperationException(@event.GetType().Name);
        }
    }
}
