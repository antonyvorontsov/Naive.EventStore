namespace Cinema.Api.Models.Responses;

internal sealed record BookingResponse(string RequestId, string Movie, string Seat, string Status, long Version);
