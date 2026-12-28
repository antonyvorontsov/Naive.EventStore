using System;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Events;

internal sealed record ItemAddedToCart(Guid Id, int Amount) : DomainEvent;
