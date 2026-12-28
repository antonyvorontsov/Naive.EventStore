# Cinema

This Minimal API follows one cinema booking from reservation to cancellation. The caller supplies a `request_id` such as `cinema-123`. Both changes go into the stream `booking-cinema-123`. Replaying that stream restores the movie, seat and current booking status.

Each stream tracks one booking. The example has no screening-wide seat inventory, so two different IDs can reserve the same seat.

## Highlights

### Domain

The aggregate uses [BookingId, Movie and Seat](Domain/ValueObjects/) so the compiler catches swapped arguments. When raising an event, it unwraps each value into a string. Replay rebuilds the value objects from those strings.

Both events carry the booking ID in `RequestId`. The first event establishes `Booking.Id`, and cancellation uses that same ID.

```csharp
public static class BookingEvents
{
    public sealed record SeatBooked(string RequestId, string Movie, string Seat) : DomainEvent;
    public sealed record BookingCancelled(string RequestId) : DomainEvent;
}
```

`Book` checks the current state before raising `SeatBooked`. Both `Apply` and replay call `When`. Only `Apply` queues an event for the next save.

```csharp
public Result<Booking> Book(BookingId id, Movie movie, Seat seat)
{
    if (Status != BookingStatus.Empty)
    {
        return Result<Booking>.Conflict("This booking already exists.");
    }

    Apply(new SeatBooked(id.Value, movie.Value, seat.Value));
    return Result<Booking>.Success(this);
}

protected override void When(DomainEvent @event)
{
    On((dynamic)@event);
}

private void On(SeatBooked booked)
{
    Id = new BookingId(booked.RequestId);
    Movie = new Movie(booked.Movie);
    Seat = new Seat(booked.Seat);
    Status = BookingStatus.Booked;
}

private void On(BookingCancelled _) => Status = BookingStatus.Cancelled;
```

### Command · BookSeatCommand

Save the booking before reading its committed version.

```csharp
var booking = new Booking();
var result = booking.Book(
    new BookingId(request.RequestId),
    new Movie(request.Movie),
    new Seat(request.Seat));
if (result.IsSuccess)
{
    await repository.SaveAsync(booking, cancellationToken);
}

return result.Map(value => new BookingDto(
    value.Id.Value,
    value.Movie.Value,
    value.Seat.Value,
    value.Status.ToString(),
    value.Version.Value));
```

### Query · GetBookingQuery

The repository replays the stream. The handler returns the current state as a DTO.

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

### Event store registration

```csharp
services.AddEventStore(store => store
    .UsePostgreSql(connectionString)
    .AddMetadataEnricher<RequestMetadataEnricher>()
    .AddAggregate<Booking, BookingId>(booking => booking
        .UseStreamId(GetEventsHandler.StreamKey)
        .AddEvent<BookingEvents.SeatBooked>("seat-booked")
        .AddEvent<BookingEvents.BookingCancelled>("booking-cancelled")));
```

### Inside the stream

After both writes in [Cinema.http](Cinema.http), the stream `booking-cinema-123` contains two events. The country belongs to each request and plays no part in replay.

| Version | Stored event name | Country metadata | Status after replay |
| --- | --- | --- | --- |
| 1 | `seat-booked` | `ES` | `Booked` |
| 2 | `booking-cancelled` | `RU` | `Cancelled` |

## Where to look

- [Event store registration](Infrastructure/EventStoreExtensions.cs) configures PostgreSQL, the metadata enricher, stream IDs and stable event names.
- [Booking](Domain/Booking.cs) enforces the cancellation rule and applies [booking events](Domain/Events/BookingEvents.cs). Its `When` method uses dynamic dispatch and shows the equivalent switch in a comment.
- [RequestValidationFilter](Api/RequestValidationFilter.cs) runs the registered [validator](Api/Models/Requests/Validators/BookSeatRequestValidator.cs) for a [booking request](Api/Models/Requests/BookSeatRequest.cs). Requests without a validator pass through.
- [BookingApi](Api/BookingApi.cs) creates commands and maps DTOs to [HTTP responses](Api/Models/Responses/BookingResponse.cs). [BookSeatHandler](Application/Bookings/Commands/Book/BookSeatHandler.cs) creates the aggregate. [CancelBookingHandler](Application/Bookings/Commands/Cancel/CancelBookingHandler.cs) loads it before applying a change.
- [Dispatcher](Application/Common/Dispatcher.cs) retries an optimistic concurrency conflict twice, waiting a random 50–200 ms before each retry. A duplicate booking ID still conflicts after three attempts and returns HTTP 409.
- [GetBookingHandler](Application/Bookings/Queries/Get/GetBookingHandler.cs) loads the aggregate through the repository and returns a [DTO](Application/Bookings/BookingDto.cs).
- [RequestMetadataEnricher](Api/RequestMetadataEnricher.cs) records a correlation ID and copies the optional `X-User-Country` header unchanged. [GetEventsHandler](Application/Bookings/Queries/GetEvents/GetEventsHandler.cs) reads one stream directly for diagnostics. Use the aggregate for business decisions.
- [DemoDatabase](Infrastructure/DemoDatabase.cs) starts a temporary PostgreSQL 18 container and creates partitions for the current and next UTC months.

## Run the example

Start a Docker-compatible runtime. From the repository root, run the app with the .NET 11 SDK.

```sh
dotnet run --project examples/Cinema -f net11.0 -- --urls http://localhost:5050
```

Send the requests in [Cinema.http](Cinema.http) in order.

| Request | Expected result |
| --- | --- |
| `POST /bookings` | HTTP 201. Seat B7 is booked for *The Silent Planet* at version 1. |
| `GET /bookings/cinema-123` | The booking reconstructed from its stream. |
| `POST /bookings/cinema-123/cancel` | HTTP 200. The booking is cancelled at version 2. |
| `GET /bookings/cinema-123/events` | Two events with different correlation IDs and countries (`ES` and `RU`). |

Try cancelling twice. The second cancellation returns HTTP 409 and the stream stays at version 2. Change `@requestId` to try another booking. Stop the app to remove the database.
