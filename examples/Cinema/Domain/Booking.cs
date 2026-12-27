using Cinema.Domain.Common;
using Naive.EventStore;
using static Cinema.Domain.Events.BookingEvents;

namespace Cinema.Domain;

public sealed class Booking : Aggregate<string>
{
    public string Movie { get; private set; } = string.Empty;
    public string Seat { get; private set; } = string.Empty;
    public BookingStatus Status { get; private set; }

    public Result<Booking> Book(string requestId, string movie, string seat)
    {
        if (Status != BookingStatus.Empty)
        {
            return Result<Booking>.Conflict("This booking already exists.");
        }

        Apply(new SeatBooked(requestId, movie, seat));
        return Result<Booking>.Success(this);
    }

    public Result<Booking> Cancel()
    {
        if (Status != BookingStatus.Booked)
        {
            return Result<Booking>.Conflict("Only an active booking can be cancelled.");
        }

        Apply(new BookingCancelled());
        return Result<Booking>.Success(this);
    }

    protected override void When(DomainEvent @event)
    {
        On((dynamic)@event);

        // Alternatively, replace the dynamic call with this switch:
        // switch (@event)
        // {
        //     case SeatBooked booked:
        //         On(booked);
        //         break;
        //     case BookingCancelled cancelled:
        //         On(cancelled);
        //         break;
        // }
    }

    private void On(SeatBooked booked)
    {
        Id = booked.RequestId;
        Movie = booked.Movie;
        Seat = booked.Seat;
        Status = BookingStatus.Booked;
    }

    private void On(BookingCancelled _) => Status = BookingStatus.Cancelled;
}
