using System;

namespace Naive.EventStore.IntegrationTests.Domains.Orders.Events;

internal sealed record OrderCreated(Guid Id) : DomainEvent;
