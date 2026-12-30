namespace Cinema.Application.Bookings.Commands.Book;

internal sealed record BookSeatCommand(string RequestId, string Movie, string Seat);
