# Cinema

This Minimal API shows how a booking changes over two HTTP requests. Each request appends an event to the same stream and records its own metadata.

## Run the example

Start a Docker-compatible runtime. From the repository root, run the app with the .NET 11 SDK.

```sh
dotnet run --project examples/Cinema -f net11.0 -- --urls http://localhost:5050
```

The app also targets `net10.0`. [DemoDatabase](Infrastructure/DemoDatabase.cs) starts a temporary PostgreSQL 18 container and provisions the current UTC partition. Stop the app to remove the database.

Send the requests in [Cinema.http](Cinema.http) in order. Change `@requestId` to try another booking in the same session.

| Request | Expected result |
| --- | --- |
| `POST /bookings` | HTTP 201. Seat B7 is booked for *The Silent Planet* at version 1. |
| `GET /bookings/cinema-123` | The repository replays the stream and returns the current booking. |
| `POST /bookings/cinema-123/cancel` | HTTP 200. The booking is cancelled at version 2. |
| `GET /bookings/cinema-123/events` | Both events appear in order with their original metadata. |

## What belongs to the booking?

The caller supplies `request_id` in the creation payload. This example uses it as the stable booking ID. The value `cinema-123` maps to the stream `booking-cinema-123`. Cancellation uses the same ID in the URL.

[Booking](Domain/Booking.cs) starts empty. A successful `Book` applies `SeatBooked`, which records the ID, movie and seat. Only a booked seat can be cancelled. Applying `BookingCancelled` changes the status and keeps the original details. During replay, `When` performs the same state transitions without queuing new events.

Creating another booking with the same key fails the expected-version check. The example tracks one booking per stream. Two different keys can still reserve the same seat because the example has no screening-wide seat inventory.

## What belongs to the request?

Both POST requests require a two-letter `X-User-Country` header. The example trusts this value and checks only its shape. A real application could obtain it from an authenticated user profile.

[RequestMetadataEnricher](Api/RequestMetadataEnricher.cs) runs in the request scope during each save. It uppercases the country code and takes `correlation_id` from the current trace ID, falling back to the HTTP request identifier when no activity exists. The sample requests supply different W3C `traceparent` headers so the traces are easy to recognize.

| Event | `country` | `correlation_id` |
| --- | --- | --- |
| `seat-booked` | `ES` | `11111111111111111111111111111111` |
| `booking-cancelled` | `RU` | `22222222222222222222222222222222` |

The aggregate can replay either event without an HTTP context. The events endpoint exposes the stored metadata for inspection in this local demo.

## Follow a command

1. [Program.cs](Program.cs) registers the PostgreSQL provider, enricher, stream mapping, event names, validators and handlers.
2. [BookingApi](Api/BookingApi.cs) binds the HTTP request. The [country filter](Api/CountryValidator.cs) checks the header on writes.
3. The scoped [dispatcher](Application/Dispatcher.cs) runs registered FluentValidation validators such as [BookSeatValidator](Application/BookSeatValidator.cs), then invokes the matching handler.
4. [BookSeatHandler](Application/BookSeatHandler.cs) creates an empty aggregate. [CancelBookingHandler](Application/CancelBookingHandler.cs) loads an existing one. Both save only when the domain returns a successful [Result](Common/Result.cs).
5. The API maps invalid input to HTTP 400, a missing booking to 404 and conflicts to 409. Try cancelling twice. The second cancellation returns 409 and the stream stays at version 2.
