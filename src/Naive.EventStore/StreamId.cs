using System;

namespace Naive.EventStore;

public readonly record struct StreamId
{
    private readonly string? _value;

    public string Value => _value ?? throw new InvalidOperationException("The stream ID is uninitialized.");

    public StreamId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        _value = value;
    }

    public override string ToString() => Value;
}
