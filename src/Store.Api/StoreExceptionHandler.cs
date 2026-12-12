using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Store.Data;

namespace Store.Api;

/// <summary>
/// Turns expected data errors into 400 and 409 responses. Anything else falls through to the
/// default handler, which returns a 500 without exposing details.
/// </summary>
public sealed class StoreExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int? status = exception switch
        {
            InvalidReferenceException => StatusCodes.Status400BadRequest,
            DataConflictException => StatusCodes.Status409Conflict,
            _ => null
        };

        if (status is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = status.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = status, Detail = exception.Message }
        });
    }
}
