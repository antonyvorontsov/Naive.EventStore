namespace Cinema.Api.Models.Requests;

internal sealed record BookSeatRequest(string RequestId, string Movie, string Seat);
