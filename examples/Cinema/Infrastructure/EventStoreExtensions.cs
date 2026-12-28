using Cinema.Api;
using Cinema.Application.Bookings.Queries.GetEvents;
using Cinema.Domain;
using Cinema.Domain.Events;
using Cinema.Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Naive.EventStore;
using Naive.EventStore.Configuration;
using Naive.EventStore.PostgreSQL;

namespace Cinema.Infrastructure;

internal static class EventStoreExtensions
{
    public static void AddCinemaEventStore(this IServiceCollection services, string connectionString)
    {
        services.AddEventStore(store => store
            .UsePostgreSql(connectionString)
            .AddMetadataEnricher<RequestMetadataEnricher>()
            .AddAggregate<Booking, BookingId>(booking => booking
                .UseStreamId(GetEventsHandler.StreamKey)
                .AddEvent<BookingEvents.SeatBooked>("seat-booked")
                .AddEvent<BookingEvents.BookingCancelled>("booking-cancelled")));
    }
}
