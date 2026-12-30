using Cinema.Domain.Common;
using Cinema.Domain.ValueObjects;
using Naive.EventStore;
using static Cinema.Domain.Events.BookingEvents;

namespace Cinema.Domain;

public sealed class Booking : Aggregate<BookingId>
{
    public Movie Movie { get; private set; }
    public Seat Seat { get; private set; }
    public BookingStatus Status { get; private set; }

    public Result<Booking> Book(BookingId id, Movie movie, Seat seat)
    {
        if (Status != BookingStatus.Empty)
        {
            return Result<Booking>.Conflict("This booking already exists.");
        }

        Apply(new SeatBooked(id.Value, movie.Value, seat.Value));
        return Result<Booking>.Success(this);
    }

    public Result<Booking> Cancel()
    {
        if (Status != BookingStatus.Booked)
        {
            return Result<Booking>.Conflict("Only an active booking can be cancelled.");
        }

        Apply(new BookingCancelled(Id.Value));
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
        Id = new BookingId(booked.RequestId);
        Movie = new Movie(booked.Movie);
        Seat = new Seat(booked.Seat);
        Status = BookingStatus.Booked;
    }

    private void On(BookingCancelled _) => Status = BookingStatus.Cancelled;
}
