using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Schedule.Api.Configuration;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Services;

namespace SmartUniversity.Schedule.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lessons")]
public sealed class LessonsController : ControllerBase
{
    private readonly LessonService _lessons;
    private readonly LessonChangeHistoryService _history;

    public LessonsController(LessonService lessons, LessonChangeHistoryService history)
    {
        _lessons = lessons;
        _history = history;
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _lessons.GetAsync(userId, id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateLessonRequest request, CancellationToken cancellationToken)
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

        return this.From(await _lessons.CreateAsync(userId, request, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateLessonRequest request, CancellationToken cancellationToken)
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

        return this.From(await _lessons.UpdateAsync(userId, id, request, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _lessons.DeleteAsync(userId, id, cancellationToken));
    }

    [HttpPost("recurring")]
    [ProducesResponseType(typeof(RecurringLessonsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Recurring([FromBody] RecurringLessonRequest request, CancellationToken cancellationToken)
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

        return this.From(await _lessons.CreateRecurringAsync(userId, request, cancellationToken));
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _lessons.CancelAsync(userId, id, cancellationToken));
    }

    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(LessonDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _lessons.CompleteAsync(userId, id, cancellationToken));
    }

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonChangeHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> History(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        return this.From(await _history.ListAsync(userId, id, cancellationToken));
    }
}
