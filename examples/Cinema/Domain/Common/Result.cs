using System;

namespace Cinema.Domain.Common;

public sealed class Result<T> where T : notnull
{
    private readonly T? _value;
    private readonly Error? _error;

    private Result(T value) => _value = value;
    private Result(Error error) => _error = error;

    public bool IsSuccess => _error is null;

    public static Result<T> Success(T value) => new(value);
    public static Result<T> NotFound(string message) => new(new Error(ErrorKind.NotFound, message));
    public static Result<T> Conflict(string message) => new(new Error(ErrorKind.Conflict, message));

    public Result<TResult> Map<TResult>(Func<T, TResult> map) where TResult : notnull
        => _error is null ? Result<TResult>.Success(map(_value!)) : new Result<TResult>(_error);

    public TResult Match<TResult>(Func<T, TResult> success, Func<Error, TResult> failure)
        => _error is null ? success(_value!) : failure(_error);
}
