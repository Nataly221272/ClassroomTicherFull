using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

internal static class ControllerResults
{
    public static IActionResult From<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.StatusCode == StatusCodes.Status204NoContent)
        {
            return controller.NoContent();
        }

        if (result.IsSuccess)
        {
            return controller.StatusCode(result.StatusCode, result.Value);
        }

        if (result.StatusCode == StatusCodes.Status409Conflict && result.Conflicts is { Count: > 0 })
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = result.Title,
                Detail = result.Detail
            };
            problem.Extensions["lessons"] = JsonSerializer.SerializeToElement(result.Conflicts, JsonOptions);
            return new ObjectResult(problem)
            {
                StatusCode = StatusCodes.Status409Conflict,
                ContentTypes = { "application/problem+json" }
            };
        }

        return controller.Problem(detail: result.Detail, statusCode: result.StatusCode, title: result.Title);
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
