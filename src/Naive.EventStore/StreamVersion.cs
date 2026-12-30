using System;
using System.Globalization;

namespace Naive.EventStore;

public readonly record struct StreamVersion : IComparable<StreamVersion>
{
    public static StreamVersion Zero => new(0);
    public bool IsNew => Value == 0;
    public long Value { get; }

    public StreamVersion(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);
        Value = value;
    }

    public int CompareTo(StreamVersion other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
