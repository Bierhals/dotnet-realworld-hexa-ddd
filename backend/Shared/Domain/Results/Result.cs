namespace Conduit.Shared.Domain.Results;

/// <summary>
/// Spike: the outcome of an operation that can fail in an expected way, built on a C# 15 closed
/// hierarchy instead of <c>ErrorOr</c>. Either <see cref="Ok{T}"/> or <see cref="Failure{T}"/>.
/// </summary>
public closed record Result<T>
{
    public static implicit operator Result<T>(T value) => new Ok<T>(value);

    public static implicit operator Result<T>(Error error) => new Failure<T>(error);
}

public sealed record Ok<T>(T Value) : Result<T>;

public sealed record Failure<T>(Error Error) : Result<T>;

/// <summary>The value of a <see cref="Result{T}"/> that succeeded without producing anything.</summary>
public readonly record struct Success;

/// <summary>An expected failure. The derived type says what kind of failure it is.</summary>
public closed record Error(string Code, string Description);

public sealed record ValidationError(string Code, string Description) : Error(Code, Description);

public sealed record NotFoundError(string Code, string Description) : Error(Code, Description);

public sealed record ConflictError(string Code, string Description) : Error(Code, Description);

public sealed record UnauthorizedError(string Code, string Description) : Error(Code, Description);

public sealed record ForbiddenError(string Code, string Description) : Error(Code, Description);
