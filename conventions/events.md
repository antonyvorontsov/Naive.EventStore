# Event representation and metadata

- Map event types to stable, explicit names per aggregate. Write the current name and retain earlier names as read aliases when renaming. Use `AddEvent<TEvent>` for small catalogs and consider a dedicated converter for large ones.
- Preserve the instant the event occurred, even when persistence happens later. The application sets `DomainEvent.OccurredAt`. The default converter omits it from JSON and restores it from the stored occurrence time during replay.
- Keep the default property naming of `System.Text.Json` unless the application supplies `JsonSerializerOptions` or replaces the converter.
- Store metadata such as actor identity alongside events. Register enrichers explicitly with `AddMetadataEnricher<T>` (scoped by default). For each nonempty save, invoke each enricher once in registration order on the same dictionary. Use `metadata[key] = value` so later assignments win. Share the resulting metadata across the batch.

## ✅ Do

```csharp
booking.AddEvent<BookingEvents.SeatBooked>("seat-booked", "seat-reserved");
metadata["actor"] = actorId;
```

## ❌ Avoid

```csharp
booking.AddEvent<BookingEvents.SeatBooked>(nameof(BookingEvents.SeatBooked));
metadata.Add("actor", actorId);
```

A CLR rename can change a derived event name. Adding an existing dictionary key throws when an earlier enricher already set it.
