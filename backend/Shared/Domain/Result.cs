using System.Diagnostics.CodeAnalysis;

namespace Conduit.Shared.Domain;

/// <summary>
/// Either <see cref="Result.Ok{T}"/> with a value or <see cref="Result.Failed{T}"/> with an
/// <see cref="Error"/>. A <c>switch</c> over both cases needs no discard arm.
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
        value = this is Result.Ok<T> ok ? ok.Value : default;
        error = (this as Result.Failed<T>)?.Error;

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
