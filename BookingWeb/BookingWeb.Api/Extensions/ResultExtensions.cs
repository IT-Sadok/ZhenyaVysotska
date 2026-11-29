using BookingWeb.Application.Common.Results;

namespace BookingWeb.Api.Extensions;

public static class ResultExtensions
{
    public static IResult Match<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        if (result.IsFailure)
        {
            return result.ToProblem();
        }
        
        return onSuccess(result.Value);
    }
    
    public static IResult Match(this Result result, Func<IResult> onSuccess)
    {
        if (result.IsFailure)
        {
            return result.ToProblem();
        }

        return onSuccess();
    }

    private static IResult ToProblem(this Result result)
    {
        if (result.IsSuccess)
            throw new InvalidOperationException("ToProblem was called on a successful result.");

        return result.Error switch
        {
            { Type: ErrorType.NotFound } => Problem(result.Error, StatusCodes.Status404NotFound),
            { Type: ErrorType.Conflict } => Problem(result.Error, StatusCodes.Status409Conflict),
            { Type: ErrorType.Unauthorized } => Problem(result.Error, StatusCodes.Status401Unauthorized),
            { Type: ErrorType.Forbidden } => Problem(result.Error, StatusCodes.Status403Forbidden),
            { Type: ErrorType.Unavailable } => Problem(result.Error, StatusCodes.Status503ServiceUnavailable),
            _ => Problem(result.Error, StatusCodes.Status400BadRequest)
        };
    }
    
    private static IResult Problem(Error error, int statusCode)
        => Results.Problem(detail: error.Description, statusCode: statusCode, title: error.Code);
}