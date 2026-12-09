using Conduit.Shared.Domain;

namespace Conduit.Shared.Application;

public static class NullableResultExtensions
{
    public static Result<T> ToResult<T>(this T? value, Error notFoundError)
        where T : class =>
        value is null ? notFoundError : value;

    public static Result<T> ToResult<T>(this T? value, Error notFoundError)
        where T : struct =>
        value is null ? notFoundError : value.Value;
}
