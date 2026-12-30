namespace Cinema.Application.Bookings;

internal sealed record BookingDto(string RequestId, string Movie, string Seat, string Status, long Version);
