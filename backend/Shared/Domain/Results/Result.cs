namespace Conduit.Shared.Domain.Results;

/// <summary>
/// Spike: the outcome of an operation that can fail in an expected way, built on a C# 15 union
/// instead of <c>ErrorOr</c>. Holds either the value or the <see cref="Error"/>.
/// </summary>
public readonly union Result<T>(T, Error);

public enum ErrorType
{
    Failure,
    Validation,
    Conflict,
    NotFound,
    Unauthorized,
    Forbidden,
}

public sealed record Error(string Code, string Description, ErrorType Type)
{
    public static Error Validation(string code, string description) => new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) => new(code, description, ErrorType.NotFound);
}

/// <summary>The value of a <see cref="Result{T}"/> that succeeded without producing anything.</summary>
public readonly record struct Success;
