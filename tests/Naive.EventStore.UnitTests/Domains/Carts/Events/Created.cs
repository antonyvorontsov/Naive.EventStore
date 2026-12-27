namespace Naive.EventStore.UnitTests.Domains.Carts.Events;

internal sealed record Created(int CartId) : DomainEvent;
