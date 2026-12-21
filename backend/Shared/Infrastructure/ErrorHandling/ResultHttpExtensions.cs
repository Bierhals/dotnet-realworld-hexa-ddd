using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Conduit.Shared.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Conduit.Shared.Infrastructure.ErrorHandling;

public static class ResultHttpExtensions
{
    public static Results<Ok<TValue>, ProblemHttpResult> ToOkResult<TValue>(this Result<TValue> result) =>
        result switch
        {
            Result.Ok<TValue>(var value) => TypedResults.Ok(value),
            Result.Failed<TValue>(var error) => error.ToProblemResult(),
        };

    public static async Task<Results<Ok<TValue>, ProblemHttpResult>> ToOkResult<TValue>(this Task<Result<TValue>> result) =>
        (await result).ToOkResult();

    public static Results<Created<TValue>, ProblemHttpResult> ToCreatedResult<TValue>(this Result<TValue> result, Func<TValue, string?> locationFactory) =>
        result switch
        {
            Result.Ok<TValue>(var value) => TypedResults.Created(locationFactory(value), value),
            Result.Failed<TValue>(var error) => error.ToProblemResult(),
        };

    public static async Task<Results<Created<TValue>, ProblemHttpResult>> ToCreatedResult<TValue>(this Task<Result<TValue>> result, Func<TValue, string?> locationFactory) =>
        (await result).ToCreatedResult(locationFactory);

    public static Results<NoContent, ProblemHttpResult> ToNoContentResult(this Result<Success> result) =>
        result switch
        {
            Result.Ok<Success> => TypedResults.NoContent(),
            Result.Failed<Success>(var error) => error.ToProblemResult(),
        };

    public static async Task<Results<NoContent, ProblemHttpResult>> ToNoContentResult(this Task<Result<Success>> result) =>
        (await result).ToNoContentResult();

    // No discard arm: Error is closed, so an unmapped kind fails the build.
    public static ProblemHttpResult ToProblemResult(this Error error) =>
        error switch
        {
            ValidationError => ToValidationProblemResult(error),
            NotFoundError => TypedResults.Problem(error.Description, statusCode: StatusCodes.Status404NotFound, type: error.Code),
            ConflictError => TypedResults.Problem(error.Description, statusCode: StatusCodes.Status409Conflict, type: error.Code),
            UnauthorizedError => TypedResults.Problem(error.Description, statusCode: StatusCodes.Status401Unauthorized, type: error.Code),
            ForbiddenError => TypedResults.Problem(error.Description, statusCode: StatusCodes.Status403Forbidden, type: error.Code),
        };

    // No type: error.Code here, unlike the other kinds. The code is the key in errors, and type keeps
    // the framework default for 422.
    private static ProblemHttpResult ToValidationProblemResult(Error error)
    {
        var errorsByCode = new Dictionary<string, string[]> { [error.Code] = [error.Description] };

        var problemDetails = new HttpValidationProblemDetails(errorsByCode)
        {
            Status = StatusCodes.Status422UnprocessableEntity,
        };

        return TypedResults.Problem(problemDetails);
    }
}
