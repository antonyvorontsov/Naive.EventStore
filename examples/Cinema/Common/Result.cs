using System;

namespace Cinema.Common;

public enum ErrorKind { Invalid, NotFound, Conflict }

public sealed record Error(ErrorKind Kind, string Message);

public sealed class Result<T> where T : notnull
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value) => _value = value;
    private Result(Error error) => _error = error;

    public bool IsSuccess => _error == null;

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Invalid(string message) => new(new Error(ErrorKind.Invalid, message));
    public static Result<T> NotFound(string message) => new(new Error(ErrorKind.NotFound, message));
    public static Result<T> Conflict(string message) => new(new Error(ErrorKind.Conflict, message));

    public TResult Match<TResult>(Func<T, TResult> success, Func<Error, TResult> failure)
        => _error == null ? success(_value!) : failure(_error);
}
