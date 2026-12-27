using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Application;
using Cinema.Common;
using Cinema.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Naive.EventStore;

namespace Cinema.Api;

internal static class BookingApi
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var bookings = app.MapGroup("/bookings");
        bookings.MapGet("/{requestId}", GetAsync);
        bookings.MapGet("/{requestId}/events", GetEventsAsync);

        var commands = bookings.MapGroup("");
        commands.AddEndpointFilter<CountryFilter>();
        commands.MapPost("/", BookAsync);
        commands.MapPost("/{requestId}/cancel", CancelAsync);
    }

    private static async Task<IResult> BookAsync(
        BookSeat request,
        Dispatcher<BookSeat, Booking> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(request, cancellationToken);
        return result.Match(
            booking => Results.Created($"/bookings/{booking.Id}", Response(booking)),
            Failure);
    }

    private static async Task<IResult> CancelAsync(
        string requestId,
        Dispatcher<CancelBooking, Booking> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new CancelBooking(requestId), cancellationToken);
        return result.Match(booking => Results.Ok(Response(booking)), Failure);
    }

    private static async Task<IResult> GetAsync(
        string requestId,
        Dispatcher<GetBooking, Booking> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new GetBooking(requestId), cancellationToken);
        return result.Match(booking => Results.Ok(Response(booking)), Failure);
    }

    private static async Task<IResult> GetEventsAsync(
        string requestId,
        Dispatcher<GetEvents, IReadOnlyList<StoredEvent>> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new GetEvents(requestId), cancellationToken);
        return result.Match(events => Results.Ok(events.Select(EventResponse)), Failure);
    }

    private static IResult Failure(Error error) => error.Kind switch
    {
        ErrorKind.Invalid => Results.BadRequest(error.Message),
        ErrorKind.NotFound => Results.NotFound(error.Message),
        ErrorKind.Conflict => Results.Conflict(error.Message),
        _ => Results.Problem()
    };

    private static object Response(Booking booking) => new
    {
        RequestId = booking.Id,
        booking.Movie,
        booking.Seat,
        Status = booking.Status.ToString(),
        Version = booking.Version.Value
    };

    private static object EventResponse(StoredEvent stored) => new
    {
        Version = stored.Number.Value,
        Type = stored.EventType,
        Data = JsonSerializer.Deserialize<JsonElement>(stored.Data),
        stored.Metadata
    };
}
