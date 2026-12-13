namespace SharedKernel;

public sealed record Success;

public sealed record Success<TValue>(TValue Value);

public sealed record Failure(Error Error);

/// <summary>Outcome of an operation without a value. Read it with an exhaustive <c>switch</c>.</summary>
public union Result(Success, Failure)
{
    public static implicit operator Result(Error error) => new Failure(error);
}

/// <summary>Outcome of an operation that returns a value. Read it with an exhaustive <c>switch</c>.</summary>
public union Result<TValue>(Success<TValue>, Failure)
{
    public static implicit operator Result<TValue>(TValue? value) =>
        value is null ? new Failure(Error.NullValue) : new Success<TValue>(value);

    public static implicit operator Result<TValue>(Error error) => new Failure(error);
}
