namespace Medical.Domain.Common;

/// <summary>The outcome of an operation that returns <typeparamref name="TValue"/> or an expected failure.</summary>
public sealed class Result<TValue> : Result, IFailureFactory<Result<TValue>>
{
    private readonly TValue? value;

    internal Result(TValue value)
        : base(null) => this.value = value;

    internal Result(Error error)
        : base(error)
    {
    }

    public TValue Value => IsSuccess
        ? value!
        : throw new InvalidOperationException($"A failed result has no value ({Error.Code}).");

    public static implicit operator Result<TValue>(TValue value) => new(value);

    public static implicit operator Result<TValue>(Error error) => Failure<TValue>(error);

    static Result<TValue> IFailureFactory<Result<TValue>>.CreateFailure(Error failure) => Failure<TValue>(failure);
}
