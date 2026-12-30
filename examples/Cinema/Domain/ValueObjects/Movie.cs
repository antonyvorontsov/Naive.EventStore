using System;

namespace Cinema.Domain.ValueObjects;

public readonly record struct Movie
{
    public string Value { get; }

    public Movie(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value;
    }
}
