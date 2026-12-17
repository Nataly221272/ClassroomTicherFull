using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Science.Api.Services;

namespace SmartUniversity.Science.Api.Controllers;

internal static class ControllerResults
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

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

        if (result.Value is not null)
        {
            var problem = new ProblemDetails
            {
                Status = result.StatusCode,
                Title = result.Title,
                Detail = result.Detail
            };
            problem.Extensions["match"] = JsonSerializer.SerializeToElement(result.Value, Json);
            return new ObjectResult(problem)
            {
                StatusCode = result.StatusCode,
                ContentTypes = { "application/problem+json" }
            };
        }

        return controller.Problem(detail: result.Detail, statusCode: result.StatusCode, title: result.Title);
    }
}
