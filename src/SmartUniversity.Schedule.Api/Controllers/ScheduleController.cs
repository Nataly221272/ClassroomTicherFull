using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/schedule")]
public sealed class ScheduleController : ControllerBase
{
    private readonly LessonService _lessons;
    private readonly ImportBatchService _imports;
    private readonly ScheduleSettingsService _settings;

    public ScheduleController(LessonService lessons, ImportBatchService imports, ScheduleSettingsService settings)
    {
        _lessons = lessons;
        _imports = imports;
        _settings = settings;
    }

    [HttpGet("settings")]
    [ProducesResponseType(typeof(ScheduleSettingsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Settings(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _settings.ReadAsync(userId, cancellationToken));
    }

    [HttpPut("settings")]
    [ProducesResponseType(typeof(ScheduleSettingsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveSettings([FromBody] UpdateScheduleSettingsRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _settings.SaveAsync(userId, request.AcademicWeekStart, cancellationToken));
    }

    [HttpGet("today")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Today([FromQuery] int offsetMinutes, [FromQuery] LessonFilter filter, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.ListTodayAsync(userId, offsetMinutes, filter, cancellationToken);
        return this.From(result);
    }

    [HttpGet("day")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Day([FromQuery] DateOnly? date, [FromQuery] LessonFilter filter, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.ListDayAsync(userId, date, filter, cancellationToken);
        return this.From(result);
    }

    [HttpGet("week")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Week([FromQuery] DateOnly? date, [FromQuery] LessonFilter filter, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.ListWeekAsync(userId, date, filter, cancellationToken);
        return this.From(result);
    }

    [HttpGet("period")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Period([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] LessonFilter filter, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.ListPeriodAsync(userId, from, to, filter, cancellationToken);
        return this.From(result);
    }

    [HttpGet("next")]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Next([FromQuery] DateTimeOffset? from, [FromQuery] LessonFilter filter, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.GetNextAsync(userId, from, filter, cancellationToken);
        if (result.IsSuccess && result.Value is null)
        {
            return NoContent();
        }

        return this.From(result);
    }

    [HttpPost("check-conflicts")]
    [ProducesResponseType(typeof(ConflictCheckDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CheckConflicts([FromBody] ConflictCheckRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _lessons.CheckConflictsAsync(userId, request, cancellationToken);
        return this.From(result);
    }

    [HttpPost("import")]
    [ProducesResponseType(typeof(ImportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ImportResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Import([FromBody] ImportScheduleRequest request, CancellationToken cancellationToken)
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

        var result = await _imports.ImportAsync(userId, request, cancellationToken);
        return this.From(result);
    }

    [HttpGet("import/history")]
    [ProducesResponseType(typeof(IReadOnlyList<ImportBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ImportHistory(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return Ok(await _imports.ListAsync(userId, cancellationToken));
    }
}
