using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartUniversity.DocumentImport.Api.Configuration;
using SmartUniversity.DocumentImport.Api.Data;
using SmartUniversity.DocumentImport.Api.DTOs;
using SmartUniversity.DocumentImport.Api.Models;
using SmartUniversity.DocumentImport.Api.Services;

namespace SmartUniversity.DocumentImport.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/documents")]
public sealed class DocumentsController(DocumentImportDbContext db, DocumentStorage storage) : ControllerBase
{
    [HttpPost("upload")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (file is null || file.Length == 0)
        {
            return Problem(title: "Файл не передан", detail: "Выберите документ в поле file.", statusCode: StatusCodes.Status400BadRequest);
        }

        StoredUpload stored;
        try
        {
            await using var stream = file.OpenReadStream();
            stored = await storage.SaveAsync(stream, file.FileName, cancellationToken);
        }
        catch (DocumentReadException ex)
        {
            return Problem(title: "Файл не принят", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }

        var existing = await db.Documents
            .Where(x => x.UserId == userId && x.Sha256 == stored.Sha256 && !x.IsDeleted)
            .Select(x => new { x.Id })
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            storage.DeleteIfOwned(stored.FullPath);
            var latest = await db.ImportJobs.Where(x => x.DocumentId == existing.Id && x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => (Guid?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Файл уже загружался",
                Detail = "Этот файл уже есть у вас. Можно открыть прежний результат, повторить распознавание или отменить загрузку."
            };
            problem.Extensions["documentId"] = existing.Id;
            problem.Extensions["latestJobId"] = latest;
            problem.Extensions["sha256"] = stored.Sha256;
            return new ObjectResult(problem) { StatusCode = StatusCodes.Status409Conflict, ContentTypes = { "application/problem+json" } };
        }

        var document = new DocumentFile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            OriginalFileName = stored.OriginalFileName,
            StoredFileName = stored.StoredFileName,
            FileFormat = stored.Format,
            FileSize = stored.Size,
            Sha256 = stored.Sha256,
            UploadedAt = DateTimeOffset.UtcNow,
            StoragePath = stored.FullPath
        };
        db.Documents.Add(document);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = document.Id }, ToDto(document, null));
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var documents = await db.Documents.AsNoTracking()
            .Where(x => x.UserId == userId && !x.IsDeleted)
            .OrderByDescending(x => x.UploadedAt)
            .ToListAsync(cancellationToken);
        var ids = documents.Select(x => x.Id).ToList();
        var jobs = await db.ImportJobs.AsNoTracking()
            .Where(x => ids.Contains(x.DocumentId) && x.UserId == userId)
            .ToListAsync(cancellationToken);
        var map = jobs
            .GroupBy(x => x.DocumentId)
            .ToDictionary(x => x.Key, x => (Guid?)x.OrderByDescending(job => job.CreatedAt).First().Id);
        return Ok(documents.Select(x => ToDto(x, map.GetValueOrDefault(x.Id))).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var document = await OwnAsync(id, userId, cancellationToken);
        if (document is null)
        {
            return NotFoundProblem();
        }

        var latest = await db.ImportJobs.AsNoTracking()
            .Where(x => x.DocumentId == id && x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return Ok(ToDto(document, latest));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = CurrentUser.Id(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var document = await OwnAsync(id, userId, cancellationToken);
        if (document is null)
        {
            return NotFoundProblem();
        }

        storage.DeleteIfOwned(document.StoragePath);
        document.IsDeleted = true;
        document.StoragePath = string.Empty;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Task<DocumentFile?> OwnAsync(Guid id, string userId, CancellationToken cancellationToken) =>
        db.Documents.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId && !x.IsDeleted, cancellationToken);

    private static DocumentDto ToDto(DocumentFile document, Guid? latestJobId) => new()
    {
        Id = document.Id,
        OriginalFileName = document.OriginalFileName,
        FileFormat = document.FileFormat,
        FileSize = document.FileSize,
        Sha256 = document.Sha256,
        UploadedAt = document.UploadedAt,
        FileDeleted = document.IsDeleted || string.IsNullOrWhiteSpace(document.StoragePath),
        LatestJobId = latestJobId
    };

    private ObjectResult NotFoundProblem() =>
        Problem(title: "Не найдено", detail: "Документ не найден.", statusCode: StatusCodes.Status404NotFound);
}
