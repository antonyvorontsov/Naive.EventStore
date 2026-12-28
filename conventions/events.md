# Event representation and metadata

- Map event types to stable, explicit names per aggregate. Write the current name and retain earlier names as read aliases when renaming. Use `AddEvent<TEvent>` for small catalogs and consider a dedicated converter for large ones.
- Include `DomainEvent.OccurredAt` in every JSON payload. Replay restores the event directly from JSON. The `occurred_at` column duplicates the timestamp for SQL queries.
- Keep the default property naming of `System.Text.Json` unless the application supplies `JsonSerializerOptions` or replaces the converter.
- Store metadata such as actor identity alongside events. Register enrichers explicitly with `AddMetadataEnricher<T>` (scoped by default). For each nonempty save, invoke each enricher once in registration order on the same dictionary. Use `metadata[key] = value` so later assignments win. Share the resulting metadata across the batch.

## Name events as business facts

Name the affected entity and describe what happened in the past tense. The name should make sense without the surrounding namespace or aggregate, even in tests and examples.

### ✅ Do

```csharp
internal sealed record CartDeleted(int CartId) : DomainEvent;
```

### ❌ Avoid

```csharp
internal sealed record Deleted(int CartId) : DomainEvent;
```

## Keep event payloads flat

Use value objects in aggregate state and domain methods. Persist their primitive values in domain events, including the aggregate ID. Use stable scalar fields such as strings, numbers, booleans and GUIDs. Flatten a composite value into named fields with explicit units where relevant.

Unwrap the values when raising an event and reconstruct them in the event handler during both application and replay. Changing a value object's properties, constructors or serialization settings must not change the stored JSON shape. When tightening domain validation, check that historical values can still be replayed.

### ✅ Do

```csharp
public sealed record SeatBooked(string RequestId, string Movie, string Seat) : DomainEvent;
```

```csharp
Apply(new SeatBooked(id.Value, movie.Value, seat.Value));
```

```csharp
private void On(SeatBooked booked)
{
    Id = new BookingId(booked.RequestId);
    Movie = new Movie(booked.Movie);
    Seat = new Seat(booked.Seat);
    Status = BookingStatus.Booked;
}
```

### ❌ Avoid

```csharp
public sealed record SeatBooked(BookingId RequestId, Movie Movie, Seat Seat) : DomainEvent;
```

With the default JSON converter, a field like `"Seat": "B7"` would become `"Seat": { "Value": "B7" }`. Existing events would then require special handling to deserialize.

## Event names and metadata

### ✅ Do

```csharp
booking.AddEvent<BookingEvents.SeatBooked>("seat-booked", "seat-reserved");
metadata["actor"] = actorId;
```

### ❌ Avoid

```csharp
booking.AddEvent<BookingEvents.SeatBooked>(nameof(BookingEvents.SeatBooked));
metadata.Add("actor", actorId);
```

A CLR rename can change a derived event name. Adding an existing dictionary key throws when an earlier enricher already set it.
