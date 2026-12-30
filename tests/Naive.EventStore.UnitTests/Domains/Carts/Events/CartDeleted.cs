namespace Naive.EventStore.UnitTests.Domains.Carts.Events;

internal sealed record CartDeleted(int CartId) : DomainEvent;
