using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/groups")]
public sealed class GroupsController : ControllerBase
{
    private readonly StudentGroupService _groups;

    public GroupsController(StudentGroupService groups) => _groups = groups;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentGroupDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _groups.ListAsync(userId, cancellationToken));
    }
}
