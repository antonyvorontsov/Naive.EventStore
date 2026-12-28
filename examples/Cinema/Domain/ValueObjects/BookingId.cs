using System;

namespace Cinema.Domain.ValueObjects;

public readonly record struct BookingId
{
    public string Value { get; }

    public BookingId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }
}
