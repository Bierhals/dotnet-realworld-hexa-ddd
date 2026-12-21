using Conduit.Shared.Domain;
using Shouldly;

namespace Conduit.Shared.Testing;

/// <summary>Assertions on a <see cref="Result{T}"/>.</summary>
public static class ResultAssertions
{
    public static T ShouldSucceed<T>(this Result<T> result) =>
        result.ShouldBeOfType<Result.Ok<T>>().Value;

    public static Error ShouldFail<T>(this Result<T> result) =>
        result.ShouldBeOfType<Result.Failed<T>>().Error;
}
