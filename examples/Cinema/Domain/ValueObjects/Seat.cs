using System;

namespace Cinema.Domain.ValueObjects;

public readonly record struct Seat
{
    public string Value { get; }

    public Seat(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }
}
