# Minimal API contracts

Keep HTTP requests in `Api/Models/Requests`, their FluentValidation validators in `Requests/Validators` and HTTP responses in `Api/Models/Responses`. Let the endpoint filter resolve validators for bound input and pass requests without a validator onward.

The endpoint translates input into a command or query, dispatches it and translates the result to HTTP. Domain rules still run inside the aggregate. Avoid validating the same input again in the dispatcher.

## ✅ Do

```csharp
var bookings = app.MapGroup("/bookings");
bookings.AddEndpointFilter<RequestValidationFilter>();
bookings.MapPost("/", BookAsync);
```

```csharp
var command = new BookSeatCommand(request.RequestId, request.Movie, request.Seat);
var result = await dispatcher.SendAsync(command, cancellationToken);
return result.Match(
    booking => Results.Created($"/bookings/{booking.RequestId}", ToResponse(booking)),
    Failure);
```

## ❌ Avoid

```csharp
var validation = await validator.ValidateAsync(request, cancellationToken);
if (!validation.IsValid)
{
    return Results.BadRequest(validation.Errors);
}

var booking = await repository.GetAsync(new BookingId(request.RequestId), cancellationToken);
return Results.Ok(booking);
```

This endpoint repeats the filter's work and exposes the domain model as an HTTP contract.
