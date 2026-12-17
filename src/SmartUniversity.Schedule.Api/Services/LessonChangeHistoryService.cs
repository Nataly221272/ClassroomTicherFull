using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class LessonChangeHistoryService
{
    private readonly ScheduleDbContext _db;

    public LessonChangeHistoryService(ScheduleDbContext db) => _db = db;

    public void Stage(
        Lesson? lesson,
        Guid recordedLessonId,
        string ownerId,
        string changeType,
        string summary,
        string? previousJson,
        string? newJson,
        ImportBatch? batch = null)
    {
        var entry = new LessonChangeHistory
        {
            Id = Guid.NewGuid(),
            RecordedLessonId = recordedLessonId,
            ImportBatch = batch,
            ImportBatchId = batch?.Id,
            OwnerUserId = ownerId,
            ChangeType = changeType,
            ChangedAt = DateTimeOffset.UtcNow,
            Summary = summary,
            PreviousValuesJson = previousJson,
            NewValuesJson = newJson
        };

        if (lesson is not null && changeType != ChangeTypes.Deleted)
        {
            entry.Lesson = lesson;
            entry.LessonId = lesson.Id;
        }

        _db.LessonChangeHistory.Add(entry);
    }

    public async Task<ServiceResult<IReadOnlyList<LessonChangeHistoryDto>>> ListAsync(
        string ownerId,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.AsNoTracking().FirstOrDefaultAsync(x => x.Id == lessonId, cancellationToken);
        if (lesson is not null && lesson.OwnerUserId != ownerId)
        {
            return NotFound();
        }

        var items = await _db.LessonChangeHistory.AsNoTracking()
            .Where(x => x.RecordedLessonId == lessonId && x.OwnerUserId == ownerId)
            .OrderByDescending(x => x.ChangedAt)
            .ToListAsync(cancellationToken);

        if (lesson is null && items.Count == 0)
        {
            return NotFound();
        }

        return ServiceResult<IReadOnlyList<LessonChangeHistoryDto>>.Ok(items.Select(Map).ToList());
    }

    private static ServiceResult<IReadOnlyList<LessonChangeHistoryDto>> NotFound() =>
        ServiceResult<IReadOnlyList<LessonChangeHistoryDto>>.Fail(
            StatusCodes.Status404NotFound,
            ScheduleRules.NotFoundTitle,
            "Занятие не найдено.");

    private static LessonChangeHistoryDto Map(LessonChangeHistory x) => new()
    {
        Id = x.Id,
        LessonId = x.RecordedLessonId,
        ImportBatchId = x.ImportBatchId,
        OwnerUserId = x.OwnerUserId,
        ChangeType = x.ChangeType,
        ChangedAt = x.ChangedAt,
        Summary = x.Summary,
        PreviousValues = ReadJson(x.PreviousValuesJson),
        NewValues = ReadJson(x.NewValuesJson),
        PayloadJson = x.PayloadJson
    };

    private static JsonElement? ReadJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
