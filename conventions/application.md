# Application boundaries

- Organize a use case as `Application/{Aggregate}/{Commands|Queries}/{Action}/`. Keep the command or query beside its handler. Put the dispatcher and handler contracts in `Application/Common`.
- Commands make decisions through aggregates and save successful changes. Queries read state. Keep shared domain results in `Domain/Common` and statuses beside their aggregate.
- Return a plain application DTO. Map inside the handler, or extract a mapper when transformations become complex. For writes, map the committed version after saving.
- Use the repository for business decisions. The Cinema events endpoint reads a single ordered stream directly to demonstrate metadata inspection.

## ✅ Do

```csharp
var booking = await repository.FindAsync(new BookingId(request.RequestId), cancellationToken);
if (booking is null)
{
    return Result<BookingDto>.NotFound("Booking not found.");
}

var dto = new BookingDto(
    booking.Id.Value,
    booking.Movie.Value,
    booking.Seat.Value,
    booking.Status.ToString(),
    booking.Version.Value);
return Result<BookingDto>.Success(dto);
```

## ❌ Avoid

```csharp
var booking = await repository.GetAsync(new BookingId(request.RequestId), cancellationToken);
return Result<Booking>.Success(booking);
```

A consumer of the second query can call `Cancel` on the returned aggregate. The DTO exposes only the state the handler chose to share.
