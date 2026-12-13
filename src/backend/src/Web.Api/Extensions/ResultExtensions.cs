using SharedKernel;

namespace Web.Api.Extensions;

public static class ResultExtensions
{
    public static TOut Match<TOut>(
        this Result result,
        Func<TOut> onSuccess,
        Func<Error, TOut> onFailure) =>
        result switch
        {
            Success => onSuccess(),
            Failure(var error) => onFailure(error)
        };

    public static TOut Match<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, TOut> onSuccess,
        Func<Error, TOut> onFailure) =>
        result switch
        {
            Success<TIn>(var value) => onSuccess(value),
            Failure(var error) => onFailure(error)
        };
}
