using System;
using System.Threading.Tasks;

namespace Conduit.Shared.Domain;

/// <summary>
/// Chains steps on a <see cref="Result{T}"/>. Each step runs only if the previous one succeeded;
/// the first failure is passed through unchanged.
/// <list type="bullet">
/// <item><c>Then</c>: the next step can fail and returns a <see cref="Result{T}"/>.</item>
/// <item><c>Map</c>: the next step cannot fail and returns a plain value.</item>
/// <item><c>Do</c>: a side effect; the value is passed on unchanged.</item>
/// </list>
/// </summary>
public static class ResultExtensions
{
    private static readonly Result<Success> OkWithoutValue = new Result.Ok<Success>(default);

    // An extension, because Result cannot declare a method Ok next to the type Ok<T> (CS0102).
    extension(Result)
    {
        public static Result<Success> Ok() => OkWithoutValue;
    }

    public static Result<TNext> Then<T, TNext>(this Result<T> result, Func<T, Result<TNext>> next) =>
        result switch
        {
            Result.Ok<T>(var value) => next(value),
            Result.Failed<T>(var error) => error,
        };

    public static async Task<Result<TNext>> ThenAsync<T, TNext>(this Result<T> result, Func<T, Task<Result<TNext>>> next) =>
        result switch
        {
            Result.Ok<T>(var value) => await next(value),
            Result.Failed<T>(var error) => error,
        };

    public static async Task<Result<TNext>> Then<T, TNext>(this Task<Result<T>> result, Func<T, Result<TNext>> next) =>
        (await result).Then(next);

    public static async Task<Result<TNext>> ThenAsync<T, TNext>(this Task<Result<T>> result, Func<T, Task<Result<TNext>>> next) =>
        await (await result).ThenAsync(next);

    public static Result<TNext> Map<T, TNext>(this Result<T> result, Func<T, TNext> map) =>
        result switch
        {
            Result.Ok<T>(var value) => map(value),
            Result.Failed<T>(var error) => error,
        };

    public static async Task<Result<TNext>> MapAsync<T, TNext>(this Result<T> result, Func<T, Task<TNext>> map) =>
        result switch
        {
            Result.Ok<T>(var value) => await map(value),
            Result.Failed<T>(var error) => error,
        };

    public static async Task<Result<TNext>> Map<T, TNext>(this Task<Result<T>> result, Func<T, TNext> map) =>
        (await result).Map(map);

    public static async Task<Result<TNext>> MapAsync<T, TNext>(this Task<Result<T>> result, Func<T, Task<TNext>> map) =>
        await (await result).MapAsync(map);

    public static Result<T> Do<T>(this Result<T> result, Action<T> action)
    {
        if (result is Result.Ok<T>(var value))
        {
            action(value);
        }

        return result;
    }

    public static async Task<Result<T>> DoAsync<T>(this Result<T> result, Func<T, Task> action)
    {
        if (result is Result.Ok<T>(var value))
        {
            await action(value);
        }

        return result;
    }

    public static async Task<Result<T>> Do<T>(this Task<Result<T>> result, Action<T> action) =>
        (await result).Do(action);

    public static async Task<Result<T>> DoAsync<T>(this Task<Result<T>> result, Func<T, Task> action) =>
        await (await result).DoAsync(action);
}
