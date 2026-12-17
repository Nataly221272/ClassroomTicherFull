using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bell-schedule")]
public sealed class BellSchedulesController : ControllerBase
{
    private readonly BellScheduleService _bells;

    public BellSchedulesController(BellScheduleService bells) => _bells = bells;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BellScheduleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _bells.ListAsync(userId, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(BellScheduleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] SaveBellScheduleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _bells.CreateAsync(userId, request, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BellScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] SaveBellScheduleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _bells.UpdateAsync(userId, id, request, cancellationToken));
    }
}
