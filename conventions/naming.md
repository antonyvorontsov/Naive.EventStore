# Naming

Use `Id` and `Ids` consistently in code, messages and documentation. Name private fields after their role, such as `_inlineEventConverter` and `_dedicatedEventConverter`.

Name types after their responsibility. Use PascalCase for types, prefix interfaces with `I` and suffix asynchronous methods with `Async`. Keep framework-defined method names.

| Role | Examples |
| --- | --- |
| [Domain event](events.md#name-events-as-business-facts) | `CartCreated`, `CartDeleted`, `ItemAddedToCart` |
| Application operation | `BookSeatCommand`, `GetBookingQuery`, `BookSeatHandler` |
| HTTP contract | `BookSeatRequest`, `BookingResponse`, `BookSeatRequestValidator` |
| Application output | `BookingDto` |
| Database inputs and results | `CreateStreamParameters`, `EventRow` |
| Integration | `CartEventConverter`, `RequestMetadataEnricher`, `PostgreSqlExtensions` |
| DI configuration | `AggregateConfigurationBuilder` |

## ✅ Do

```csharp
EnsureEventStoreIsRegistered(services);
await SaveSnapshotIfNeededAsync(streamId, aggregate, cancellationToken);
```

## ❌ Avoid

```csharp
Check(services);
await Process(streamId, aggregate, cancellationToken);
```

The caller should be able to tell what is checked and when an operation is conditional. See [test naming](testing.md) for scenario names.
