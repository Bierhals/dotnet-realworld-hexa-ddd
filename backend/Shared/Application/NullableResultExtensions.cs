using Conduit.Shared.Domain;

namespace Conduit.Shared.Application;

public static class NullableResultExtensions
{
    public static Result<T> ToResult<T>(this T? value, Error errorIfNull)
        where T : class =>
        value is null ? errorIfNull : value;

    public static Result<T> ToResult<T>(this T? value, Error errorIfNull)
        where T : struct =>
        value is null ? errorIfNull : value.Value;
}
