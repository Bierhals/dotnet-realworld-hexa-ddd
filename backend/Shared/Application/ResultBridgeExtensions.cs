using Conduit.Shared.Domain.Results;
using ErrorOr;
using Error = ErrorOr.Error;
using ResultError = Conduit.Shared.Domain.Results.Error;
using Success = ErrorOr.Success;

namespace Conduit.Shared.Application;

/// <summary>
/// Spike: converts the closed <see cref="Result{T}"/> into <see cref="ErrorOr{TValue}"/> where it
/// meets code that has not been migrated yet, such as the CQRS handler interfaces.
/// </summary>
public static class ResultBridgeExtensions
{
    public static ErrorOr<T> ToErrorOr<T>(this Result<T> result) =>
        result switch
        {
            Ok<T>(var value) => value,
            Failure<T>(var error) => ToErrorOrError(error),
        };

    public static ErrorOr<Success> ToErrorOr(this Result<Domain.Results.Success> result) =>
        result switch
        {
            Ok<Domain.Results.Success> => Result.Success,
            Failure<Domain.Results.Success>(var error) => ToErrorOrError(error),
        };

    // No discard arm: the compiler knows every kind of error.
    private static Error ToErrorOrError(ResultError error) =>
        error switch
        {
            ValidationError => Error.Validation(error.Code, error.Description),
            NotFoundError => Error.NotFound(error.Code, error.Description),
            ConflictError => Error.Conflict(error.Code, error.Description),
            UnauthorizedError => Error.Unauthorized(error.Code, error.Description),
            ForbiddenError => Error.Forbidden(error.Code, error.Description),
        };
}
