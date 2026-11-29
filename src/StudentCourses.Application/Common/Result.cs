using System.Diagnostics.CodeAnalysis;

namespace StudentCourses.Application.Common;

/// <summary>
/// Outcome of a use case without a return value. Expected failures (validation, not found, conflict) are
/// results, not exceptions (ADR-05); exceptions are reserved for unexpected faults.
/// </summary>
public class Result
{
    private static readonly Result SuccessResult = new(null);

    protected Result(Error? error) => Error = error;

    /// <summary><c>null</c> on success; never <c>null</c> on failure.</summary>
    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => Error is not null;

    public static Result Success() => SuccessResult;

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static Result<T> Success<T>(T value) => Result<T>.Success(value);

    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Outcome of a use case that returns <typeparamref name="T"/> on success.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, Error? error)
        : base(error) => _value = value;

    /// <summary>The success value. Throws <see cref="InvalidOperationException"/> on a failed result.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot read the value of a failed result ({Error}).");

    /// <summary>Creates a success. The value must not be <c>null</c>; "nothing found" is a <see cref="ErrorType.NotFound"/> failure.</summary>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, null);
    }

    public static new Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(default, error);
    }

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
