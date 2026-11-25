using Foundation.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace M2K.Infrastructure.Common;

/// <summary>
/// Extension methods to standardize mapping between Foundation's OperationResult and ASP.NET Core ActionResults / ProblemDetails.
/// </summary>
public static class ResultExtensions
{
    public static ActionResult ToActionResult(this OperationResult result)
    {
        if (result.IsSuccess)
        {
            return new NoContentResult();
        }

        return MapErrorToActionResult(result.Error);
    }

    public static ActionResult<T> ToActionResult<T>(this OperationResult<T> result)
    {
        if (result.IsSuccess)
        {
            return new OkObjectResult(result.Value);
        }

        return MapErrorToActionResult(result.Error);
    }

    private static ObjectResult MapErrorToActionResult(OperationError? error)
    {
        var statusCode = error?.Code switch
        {
            "not_found" => StatusCodes.Status404NotFound,
            "validation_error" => StatusCodes.Status400BadRequest,
            "conflict" => StatusCodes.Status409Conflict,
            "unauthorized" => StatusCodes.Status401Unauthorized,
            "forbidden" => StatusCodes.Status403Forbidden,
            "service_unavailable" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = error?.Message ?? "Ocorreu um erro no processamento.",
            Detail = error?.Code,
            Type = $"https://httpstatuses.io/{statusCode}"
        };

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
