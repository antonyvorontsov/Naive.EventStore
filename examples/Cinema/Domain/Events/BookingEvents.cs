using Naive.EventStore;

namespace Cinema.Domain.Events;

public static class BookingEvents
{
    public sealed record SeatBooked(string RequestId, string Movie, string Seat) : DomainEvent;
    public sealed record BookingCancelled(string RequestId) : DomainEvent;
}
