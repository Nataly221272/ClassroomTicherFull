using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/classrooms")]
public sealed class ClassroomsController : ControllerBase
{
    private readonly ClassroomService _classrooms;

    public ClassroomsController(ClassroomService classrooms) => _classrooms = classrooms;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ClassroomDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _classrooms.ListAsync(userId, cancellationToken));
    }
}
