using System;
using ErrorOr;
using UnionError = Conduit.Shared.Domain.Results.Error;
using UnionErrorType = Conduit.Shared.Domain.Results.ErrorType;
using UnionSuccess = Conduit.Shared.Domain.Results.Success;

namespace Conduit.Shared.Application;

/// <summary>
/// Spike: converts the union based <see cref="Domain.Results.Result{T}"/> into <see cref="ErrorOr{TValue}"/>
/// where it meets code that has not been migrated yet, such as the CQRS handler interfaces.
/// </summary>
public static class ResultBridgeExtensions
{
    public static ErrorOr<T> ToErrorOr<T>(this Domain.Results.Result<T> result) =>
        result switch
        {
            T value => value,
            UnionError error => ToErrorOrError(error),
            // default(Result<T>) holds neither case; the compiler does not warn about it.
            _ => throw new InvalidOperationException("The result holds no value."),
        };

    public static ErrorOr<Success> ToErrorOr(this Domain.Results.Result<UnionSuccess> result) =>
        result switch
        {
            UnionSuccess => Result.Success,
            UnionError error => ToErrorOrError(error),
            _ => throw new InvalidOperationException("The result holds no value."),
        };

    private static Error ToErrorOrError(UnionError error) =>
        error.Type switch
        {
            UnionErrorType.Validation => Error.Validation(error.Code, error.Description),
            UnionErrorType.Conflict => Error.Conflict(error.Code, error.Description),
            UnionErrorType.NotFound => Error.NotFound(error.Code, error.Description),
            UnionErrorType.Unauthorized => Error.Unauthorized(error.Code, error.Description),
            UnionErrorType.Forbidden => Error.Forbidden(error.Code, error.Description),
            UnionErrorType.Failure => Error.Failure(error.Code, error.Description),
            _ => Error.Unexpected(error.Code, error.Description),
        };
}
