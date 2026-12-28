using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cinema.Api.Models.Requests;
using Cinema.Api.Models.Responses;
using Cinema.Application.Bookings;
using Cinema.Application.Bookings.Commands.Book;
using Cinema.Application.Bookings.Commands.Cancel;
using Cinema.Application.Bookings.Queries.Get;
using Cinema.Application.Bookings.Queries.GetEvents;
using Cinema.Application.Common;
using Cinema.Domain.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Naive.EventStore;

namespace Cinema.Api;

internal static class BookingApi
{
    public static void MapBookingEndpoints(this WebApplication app)
    {
        var bookings = app.MapGroup("/bookings");
        bookings.AddEndpointFilter<RequestValidationFilter>();
        bookings.MapPost("/", BookAsync);

        var booking = bookings.MapGroup("/{requestId:regex(^[a-zA-Z0-9_-]+$)}");
        booking.MapGet("/", GetAsync);
        booking.MapGet("/events", GetEventsAsync);
        booking.MapPost("/cancel", CancelAsync);
    }

    private static async Task<IResult> BookAsync(
        BookSeatRequest request,
        Dispatcher<BookSeatCommand, BookingDto> dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new BookSeatCommand(request.RequestId, request.Movie, request.Seat);
        var result = await dispatcher.SendAsync(command, cancellationToken);
        return result.Match(
            booking => Results.Created($"/bookings/{booking.RequestId}", ToResponse(booking)),
            Failure);
    }

    private static async Task<IResult> CancelAsync(
        string requestId,
        Dispatcher<CancelBookingCommand, BookingDto> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new CancelBookingCommand(requestId), cancellationToken);
        return result.Match(booking => Results.Ok(ToResponse(booking)), Failure);
    }

    private static async Task<IResult> GetAsync(
        string requestId,
        Dispatcher<GetBookingQuery, BookingDto> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new GetBookingQuery(requestId), cancellationToken);
        return result.Match(booking => Results.Ok(ToResponse(booking)), Failure);
    }

    private static async Task<IResult> GetEventsAsync(
        string requestId,
        Dispatcher<GetEventsQuery, IReadOnlyList<StoredEvent>> dispatcher,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new GetEventsQuery(requestId), cancellationToken);
        return result.Match(events => Results.Ok(events.Select(ToResponse)), Failure);
    }

    private static IResult Failure(Error error) => error.Kind switch
    {
        ErrorKind.NotFound => Results.NotFound(error.Message),
        ErrorKind.Conflict => Results.Conflict(error.Message),
        _ => Results.Problem()
    };

    private static BookingResponse ToResponse(BookingDto booking)
        => new(booking.RequestId, booking.Movie, booking.Seat, booking.Status, booking.Version);

    private static EventResponse ToResponse(StoredEvent stored)
        => new(
            stored.Number.Value,
            stored.EventType,
            JsonSerializer.Deserialize<JsonElement>(stored.Data),
            stored.Metadata);
}
