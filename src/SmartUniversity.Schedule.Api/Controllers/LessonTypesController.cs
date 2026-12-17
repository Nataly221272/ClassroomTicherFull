using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lesson-types")]
public sealed class LessonTypesController : ControllerBase
{
    private readonly LessonTypeService _types;

    public LessonTypesController(LessonTypeService types) => _types = types;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LessonTypeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _types.ListAsync(cancellationToken));
    }
}
