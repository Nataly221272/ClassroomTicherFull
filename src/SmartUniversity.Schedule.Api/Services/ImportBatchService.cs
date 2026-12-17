using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class ImportBatchService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ScheduleDbContext _db;
    private readonly LessonService _lessons;
    private readonly LessonChangeHistoryService _history;

    public ImportBatchService(ScheduleDbContext db, LessonService lessons, LessonChangeHistoryService history)
    {
        _db = db;
        _lessons = lessons;
        _history = history;
    }

    public async Task<ServiceResult<ImportResultDto>> ImportAsync(
        string ownerId,
        ImportScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var key = LessonService.CleanExternal(request.IdempotencyKey);
        if (key is not null && key.Length > 200)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Ключ идемпотентности длиннее 200 символов.");
        }

        var replay = await ReplayAsync(ownerId, request.BatchId, key, cancellationToken);
        if (replay is not null)
        {
            return replay;
        }

        var source = request.Source?.Trim();
        if (string.IsNullOrEmpty(source))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите источник импорта.");
        }

        if (request.Lessons is null || request.Lessons.Count == 0)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "В пакете нет занятий.");
        }

        if (request.Lessons.Count > ScheduleRules.MaxImportItems)
        {
            return ServiceResult<ImportResultDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                $"В одном пакете не больше {ScheduleRules.MaxImportItems} занятий.");
        }

        var now = DateTimeOffset.UtcNow;
        var batch = new ImportBatch
        {
            Id = request.BatchId is Guid batchId && batchId != Guid.Empty ? batchId : Guid.NewGuid(),
            OwnerUserId = ownerId,
            Status = "Completed",
            Source = source,
            SourceType = string.IsNullOrWhiteSpace(request.SourceType) ? "Json" : request.SourceType.Trim(),
            IdempotencyKey = key,
            CreatedAt = now,
            StartedAt = now,
            FinishedAt = now
        };
        _db.ImportBatches.Add(batch);

        var externalIds = request.Lessons.Select(x => LessonService.CleanExternal(x.ExternalId)).ToList();
        var duplicated = externalIds
            .Where(x => x is not null)
            .GroupBy(x => x)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key!)
            .ToHashSet(StringComparer.Ordinal);

        var items = new List<ImportItemResultDto>();
        var written = new List<Guid>();
        var pending = new List<Lesson>();
        var created = 0;
        var updated = 0;
        var skipped = 0;
        var ambiguous = 0;
        var errors = 0;

        for (var index = 0; index < request.Lessons.Count; index++)
        {
            var item = request.Lessons[index];
            var externalId = externalIds[index];
            var position = index + 1;

            if (externalId is not null && duplicated.Contains(externalId))
            {
                ambiguous++;
                items.Add(Row(position, ImportOutcomes.Ambiguous, externalId, null, "В пакете несколько занятий с одним внешним идентификатором. Строки не изменены."));
                continue;
            }

            if (externalId is not null)
            {
                var matches = await _lessons.FindByExternalIdAsync(ownerId, externalId, cancellationToken);
                if (matches.Count > 1)
                {
                    ambiguous++;
                    items.Add(Row(position, ImportOutcomes.Ambiguous, externalId, null, "Найдено несколько занятий с этим внешним идентификатором. Строки не изменены."));
                    continue;
                }

                if (matches.Count == 1)
                {
                    var outcome = await UpdateExistingAsync(ownerId, matches[0], item, externalId, request, batch, pending, now, cancellationToken);
                    outcome.Index = position;
                    Count(outcome.Outcome, ref created, ref updated, ref skipped, ref ambiguous, ref errors);
                    if (outcome.LessonId is Guid lessonId && outcome.Outcome is ImportOutcomes.Updated)
                    {
                        written.Add(lessonId);
                    }

                    items.Add(outcome);
                    continue;
                }
            }

            var prepared = await _lessons.PrepareNewAsync(ownerId, item, cancellationToken);
            if (!prepared.IsSuccess || prepared.Value is null)
            {
                errors++;
                items.Add(Row(position, ImportOutcomes.Error, externalId, null, prepared.Detail ?? "Не удалось создать занятие."));
                continue;
            }

            var lesson = prepared.Value;
            lesson.ImportedAt = now;
            var conflicts = await _lessons.FindConflictsAsync(ownerId, lesson.StartsAt!.Value, lesson.EndsAt!.Value, lesson.Id, pending, cancellationToken);
            if (conflicts.Count > 0 && !request.ConfirmConflicts)
            {
                _db.Lessons.Remove(lesson);
                errors++;
                items.Add(Row(position, ImportOutcomes.Error, externalId, null, LessonMapper.ConflictDetailList(conflicts)));
                continue;
            }

            _history.Stage(lesson, lesson.Id, ownerId, ChangeTypes.Imported, "Занятие импортировано.", null, LessonMapper.ToJson(lesson), batch);
            pending.Add(lesson);
            written.Add(lesson.Id);
            created++;
            items.Add(Row(position, ImportOutcomes.Created, externalId, lesson.Id, null));
        }

        var result = new ImportResultDto
        {
            BatchId = batch.Id,
            Status = batch.Status,
            ItemsTotal = request.Lessons.Count,
            ItemsImported = created + updated,
            Created = created,
            Updated = updated,
            Skipped = skipped,
            Ambiguous = ambiguous,
            Errors = errors,
            LessonIds = written,
            Items = items
        };
        batch.ItemsTotal = result.ItemsTotal;
        batch.ItemsImported = result.ItemsImported;
        batch.ResultJson = JsonSerializer.Serialize(result, Json);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ImportResultDto>.Created(result);
    }

    public async Task<IReadOnlyList<ImportBatchDto>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        var items = await _db.ImportBatches.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return items.Select(x => new ImportBatchDto
        {
            Id = x.Id,
            OwnerUserId = x.OwnerUserId,
            Status = x.Status,
            Source = x.Source,
            SourceType = x.SourceType,
            IdempotencyKey = x.IdempotencyKey,
            CreatedAt = x.CreatedAt,
            StartedAt = x.StartedAt,
            FinishedAt = x.FinishedAt,
            ErrorMessage = x.ErrorMessage,
            ItemsTotal = x.ItemsTotal,
            ItemsImported = x.ItemsImported
        }).ToList();
    }

    private async Task<ImportItemResultDto> UpdateExistingAsync(
        string ownerId,
        Lesson lesson,
        CreateLessonRequest item,
        string externalId,
        ImportScheduleRequest request,
        ImportBatch batch,
        List<Lesson> pending,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (LessonService.IsManuallyProtected(lesson) && !request.OverwriteManualEdits)
        {
            return Row(0, ImportOutcomes.Skipped, externalId, lesson.Id, "Занятие изменено вручную после импорта. Перезапись не запрошена.");
        }

        var slot = await _lessons.ResolveImportSlotAsync(ownerId, item, cancellationToken);
        if (!slot.IsSuccess || slot.Value is null)
        {
            return Row(0, ImportOutcomes.Error, externalId, lesson.Id, slot.Detail ?? "Не удалось обновить занятие.");
        }

        if (LessonService.SameImport(lesson, slot.Value, externalId))
        {
            return Row(0, ImportOutcomes.Skipped, externalId, lesson.Id, "Без изменений.");
        }

        var conflicts = await _lessons.FindConflictsAsync(ownerId, slot.Value.Start, slot.Value.End, lesson.Id, pending, cancellationToken);
        if (conflicts.Count > 0 && !request.ConfirmConflicts)
        {
            return Row(0, ImportOutcomes.Error, externalId, lesson.Id, LessonMapper.ConflictDetailList(conflicts));
        }

        var previous = LessonMapper.ToJson(lesson);
        _lessons.ApplyImportSlot(lesson, slot.Value, externalId, now, now);
        pending.Add(lesson);
        _history.Stage(lesson, lesson.Id, ownerId, ChangeTypes.Imported, "Занятие обновлено импортом.", previous, LessonMapper.ToJson(lesson), batch);
        return Row(0, ImportOutcomes.Updated, externalId, lesson.Id, null);
    }

    private async Task<ServiceResult<ImportResultDto>?> ReplayAsync(
        string ownerId,
        Guid? batchId,
        string? key,
        CancellationToken cancellationToken)
    {
        ImportBatch? byId = null;
        if (batchId is Guid id && id != Guid.Empty)
        {
            byId = await _db.ImportBatches.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (byId is not null && byId.OwnerUserId != ownerId)
            {
                return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Пакет импорта не найден.");
            }
        }

        ImportBatch? byKey = null;
        if (key is not null)
        {
            byKey = await _db.ImportBatches.FirstOrDefaultAsync(
                x => x.OwnerUserId == ownerId && x.IdempotencyKey == key,
                cancellationToken);
        }

        if (byId is not null && byKey is not null && byId.Id != byKey.Id)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Ключ и пакет относятся к разным импортам.");
        }

        if (batchId is Guid requestedId && requestedId != Guid.Empty && byId is null && byKey is not null && byKey.Id != requestedId)
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Ключ уже связан с другим пакетом.");
        }

        if (byId is not null && key is not null && !string.Equals(byId.IdempotencyKey, key, StringComparison.Ordinal))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Ключ не совпадает с пакетом.");
        }

        var existing = byId ?? byKey;
        if (existing is null)
        {
            return null;
        }

        if (existing.Status != "Completed" || string.IsNullOrWhiteSpace(existing.ResultJson))
        {
            return ServiceResult<ImportResultDto>.Fail(StatusCodes.Status409Conflict, ScheduleRules.ConflictTitle, "Пакет импорта уже принят и не может быть повторно записан.");
        }

        var stored = JsonSerializer.Deserialize<ImportResultDto>(existing.ResultJson, Json);
        return stored is null
            ? ServiceResult<ImportResultDto>.Fail(StatusCodes.Status409Conflict, ScheduleRules.ConflictTitle, "Пакет импорта уже принят и не может быть повторно записан.")
            : ServiceResult<ImportResultDto>.Ok(stored);
    }

    private static void Count(
        string outcome,
        ref int created,
        ref int updated,
        ref int skipped,
        ref int ambiguous,
        ref int errors)
    {
        switch (outcome)
        {
            case ImportOutcomes.Created:
                created++;
                break;
            case ImportOutcomes.Updated:
                updated++;
                break;
            case ImportOutcomes.Skipped:
                skipped++;
                break;
            case ImportOutcomes.Ambiguous:
                ambiguous++;
                break;
            default:
                errors++;
                break;
        }
    }

    private static ImportItemResultDto Row(int index, string outcome, string? externalId, Guid? lessonId, string? detail) => new()
    {
        Index = index,
        Outcome = outcome,
        ExternalId = externalId,
        LessonId = lessonId,
        Detail = detail
    };
}
