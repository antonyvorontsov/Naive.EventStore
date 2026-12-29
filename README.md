# Naive.EventStore

A small event sourcing library for .NET 10 and 11. The PostgreSQL provider uses Dapper and Npgsql.

## Register the store

Reference `Naive.EventStore.PostgreSQL` and supply your application's connection string.
Given an `Order : Aggregate<Guid>` and an `OrderCreated : DomainEvent`, register the repository in Microsoft DI.

```csharp
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore;
using Naive.EventStore.Configuration;
using Naive.EventStore.PostgreSQL;

services.AddEventStore(store => store
    .UsePostgreSql(connectionString)
    .AddAggregate<Order, Guid>(order => order
        .UseStreamId(id => $"order-{id}")
        .AddEvent<OrderCreated>("order-created")));
```

Inject `IAggregateRepository<Order, Guid>` into a scoped service. Pass a cancellation token to each operation.

```csharp
var order = new Order();
order.Create(orderId);
await repository.SaveAsync(order, cancellationToken);
var restored = await repository.GetAsync(orderId, cancellationToken);
```

For larger catalogs, define a `JsonEventConverter<Order>` subclass, call `Register<TEvent>` in its constructor and replace the inline event registrations with `.UseEventConverter<OrderEventConverter>()`.
Keep stream IDs and persisted event names stable across releases.

An aggregate can dispatch events in `When` with a pattern switch or with overloaded handlers.
With dynamic dispatch, use a separate handler name and a fallback for unknown events.

```csharp
protected override void When(DomainEvent @event) => Handle((dynamic)@event);

private void Handle(OrderCreated created) => Id = created.Id;
private void Handle(DomainEvent unknown) => throw new InvalidOperationException(unknown.GetType().Name);
```

## Prepare PostgreSQL

Reference `Naive.EventStore.PostgreSQL.Migrations` from your migration project.
Execute `Sql.PartitionedEventStore` once, then provision the current and upcoming UTC months.
For example, with an open Npgsql connection and Dapper:

```csharp
using System;
using Dapper;
using Naive.EventStore.PostgreSQL.Migrations;

await connection.ExecuteAsync(Sql.PartitionedEventStore);
var now = DateTimeOffset.UtcNow;
foreach (var month in new[] { now, now.AddMonths(1) })
{
    await connection.ExecuteAsync(Sql.CreateMonthlyPartition(new MonthlyPartition(month)));
}
```

Schedule future partitions before each month begins. Keep older partitions writable because each stream stays in its creation month.

## Examples

The [Cinema Minimal API](examples/Cinema/) uses Naive.EventStore to book a seat and cancel a booking.
Follow the [Cinema walkthrough](examples/Cinema/README.md) to run the app and inspect the stored events and their request metadata.
