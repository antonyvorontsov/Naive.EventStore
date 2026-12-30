namespace Cinema.Domain.Common;

public sealed record Error(ErrorKind Kind, string Message);
