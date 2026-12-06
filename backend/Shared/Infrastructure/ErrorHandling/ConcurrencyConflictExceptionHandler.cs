using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Shared.Infrastructure.ErrorHandling;

/// <summary>
/// Reports a write that lost against a concurrent one as <c>409 Conflict</c> instead of a server
/// error: the request was fine, the data it was based on has changed, and the caller can load it
/// again and retry. Everything else is left to the default handling.
/// </summary>
public sealed class ConcurrencyConflictExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Type = "Concurrency.Conflict",
                Detail = "The resource was changed by another request in the meantime. Load it again and retry.",
            },
        });
    }
}
