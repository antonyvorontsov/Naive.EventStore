using System;

namespace Naive.EventStore.IntegrationTests.Domains.Carts.Events;

internal sealed record Added(Guid Id, int Amount) : DomainEvent;
