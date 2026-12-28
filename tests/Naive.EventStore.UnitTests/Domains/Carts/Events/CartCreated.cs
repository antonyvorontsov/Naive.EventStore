namespace Naive.EventStore.UnitTests.Domains.Carts.Events;

internal sealed record CartCreated(int CartId) : DomainEvent;
