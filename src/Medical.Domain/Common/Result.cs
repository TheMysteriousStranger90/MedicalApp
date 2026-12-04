using System.Diagnostics.CodeAnalysis;

namespace Medical.Domain.Common;

/// <summary>The outcome of an operation that can fail in an expected way.</summary>
public class Result : IFailureFactory<Result>
{
    private readonly Error? error;

    protected Result(Error? error) => this.error = error;

    [MemberNotNullWhen(false, nameof(error))]
    public bool IsSuccess => error is null;

    public bool IsFailure => !IsSuccess;

    public Error Error => error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new(null);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static Result<TValue> Success<TValue>(TValue value) => new(value);

    public static Result<TValue> Failure<TValue>(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<TValue>(error);
    }

    public static implicit operator Result(Error error) => Failure(error);

    static Result IFailureFactory<Result>.CreateFailure(Error failure) => Failure(failure);
}
