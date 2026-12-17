using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartUniversity.Science.Api.Configuration;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Services.Reports;

namespace SmartUniversity.Science.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly ReportService _reports;

    public ReportsController(ReportService reports) => _reports = reports;

    [HttpPost("bibliography/docx")]
    public Task<IActionResult> Docx([FromBody] ReportRequest request, CancellationToken cancellationToken)
        => FileAsync(request, "docx", "nauchnye-trudy.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", cancellationToken);

    [HttpPost("bibliography/xlsx")]
    public Task<IActionResult> Xlsx([FromBody] ReportRequest request, CancellationToken cancellationToken)
        => FileAsync(request, "xlsx", "nauchnye-trudy.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", cancellationToken);

    [HttpPost("bibliography/pdf")]
    public Task<IActionResult> Pdf([FromBody] ReportRequest request, CancellationToken cancellationToken)
        => FileAsync(request, "pdf", "nauchnye-trudy.pdf", "application/pdf", cancellationToken);

    [HttpPost("annual")]
    public async Task<IActionResult> Annual([FromBody] ReportRequest request, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        if (teacherId is null)
        {
            return Unauthorized();
        }

        var result = await _reports.AnnualAsync(teacherId, request, cancellationToken);
        if (!result.IsSuccess || result.Value is null)
        {
            return this.From(result);
        }

        var format = (request.Format ?? "docx").Trim().ToLowerInvariant();
        var (name, type) = format switch
        {
            "xlsx" => ("godovoy-otchet.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),
            "pdf" => ("godovoy-otchet.pdf", "application/pdf"),
            _ => ("godovoy-otchet.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
        };
        return File(result.Value, type, name);
    }

    private async Task<IActionResult> FileAsync(ReportRequest request, string format, string fileName, string contentType, CancellationToken cancellationToken)
    {
        var teacherId = CurrentUser.Id(User);
        if (teacherId is null)
        {
            return Unauthorized();
        }

        var result = await _reports.BibliographyAsync(teacherId, request, format, cancellationToken);
        return result.IsSuccess && result.Value is not null ? File(result.Value, contentType, fileName) : this.From(result);
    }
}
