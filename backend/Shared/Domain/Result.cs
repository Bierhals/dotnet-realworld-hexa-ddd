using System.Diagnostics.CodeAnalysis;

namespace Conduit.Shared.Domain;

/// <summary>
/// The outcome of an operation that can fail in an expected way: either <see cref="Result.Ok{T}"/>
/// with the value or <see cref="Result.Failed{T}"/> with the <see cref="Error"/>. The hierarchy is
/// closed, so a switch over both cases is exhaustive without a discard arm.
/// </summary>
public closed record Result<T>
{
    public static implicit operator Result<T>(T value) => new Result.Ok<T>(value);

    public static implicit operator Result<T>(Error error) => new Result.Failed<T>(error);

    /// <summary>
    /// For an early return in imperative code: <c>if (!result.TryGetValue(out var value, out var error)) return error;</c>
    /// </summary>
    public bool TryGetValue([MaybeNullWhen(false)] out T value, [NotNullWhen(false)] out Error? error)
    {
        (value, error) = this switch
        {
            Result.Ok<T>(var succeeded) => (succeeded, null),
            Result.Failed<T>(var failed) => (default(T), failed),
        };

        return error is null;
    }
}

public static class Result
{
    public static Result<Success> Success { get; } = new Ok<Success>(default);

    public sealed record Ok<T>(T Value) : Result<T>;

    public sealed record Failed<T>(Error Error) : Result<T>;
}

/// <summary>The value of a <see cref="Result{T}"/> that succeeded without producing anything.</summary>
public readonly record struct Success;
