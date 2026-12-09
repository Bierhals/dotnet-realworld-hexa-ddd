using Conduit.Shared.Domain;
using Shouldly;

namespace Conduit.Testing;

/// <summary>Assertions on a <see cref="Result{T}"/>, linked into every test project.</summary>
internal static class ResultAssertions
{
    public static T ShouldSucceed<T>(this Result<T> result) =>
        result.ShouldBeOfType<Succeeded<T>>().Value;

    public static Error ShouldFail<T>(this Result<T> result) =>
        result.ShouldBeOfType<Failed<T>>().Error;
}
