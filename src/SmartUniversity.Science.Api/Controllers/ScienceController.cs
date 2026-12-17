using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Services.Statistics;

namespace SmartUniversity.Science.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/science")]
public sealed class ScienceController : ControllerBase
{
    private readonly StatisticsService _statistics;

    public ScienceController(StatisticsService statistics) => _statistics = statistics;

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics([FromQuery] int? yearFrom, [FromQuery] int? yearTo, [FromQuery] string? source, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        return teacherId is null ? Unauthorized() : Ok(await _statistics.GetAsync(teacherId, yearFrom, yearTo, source, cancellationToken));
    }

    [HttpGet("statistics/years")]
    public async Task<IActionResult> Years(CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        return teacherId is null ? Unauthorized() : Ok(await _statistics.YearsAsync(teacherId, cancellationToken));
    }

    [HttpGet("statistics/types")]
    public async Task<IActionResult> Types([FromQuery] int? yearFrom, [FromQuery] int? yearTo, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        return teacherId is null ? Unauthorized() : Ok(await _statistics.TypesAsync(teacherId, yearFrom, yearTo, cancellationToken));
    }

    [HttpGet("metrics")]
    public async Task<IActionResult> Metrics([FromQuery] string? source, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        return teacherId is null ? Unauthorized() : Ok(await _statistics.MetricsAsync(teacherId, source, cancellationToken));
    }

    [HttpPost("metrics")]
    public async Task<IActionResult> SaveMetric([FromBody] SaveMetricRequest request, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        return teacherId is null ? Unauthorized() : this.From(await _statistics.SaveOfficialAsync(teacherId, request, cancellationToken));
    }
}
