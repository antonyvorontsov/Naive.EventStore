using System;
using System.Runtime.CompilerServices;

namespace Naive.EventStore.Configuration;

internal static class EnumExtensions
{
    public static void ThrowIfUndefined<TEnum>(
        this TEnum value,
        [CallerArgumentExpression(nameof(value))] string? paramName = null)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "The enum value is undefined.");
        }
    }
}
