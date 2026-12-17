using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class LessonTypeService
{
    private readonly ScheduleDbContext _db;

    public LessonTypeService(ScheduleDbContext db) => _db = db;

    public async Task<IReadOnlyList<LessonTypeDto>> ListAsync(CancellationToken cancellationToken)
    {
        var items = await _db.LessonTypes.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return items.Select(x => new LessonTypeDto
        {
            Id = x.Id,
            Code = x.Code,
            Name = x.Name,
            SortOrder = x.SortOrder,
            IsActive = x.IsActive
        }).ToList();
    }

    public async Task<ServiceResult<LessonType>> ResolveAsync(int? id, string? code, CancellationToken cancellationToken)
    {
        if (id is int typeId)
        {
            var byId = await _db.LessonTypes.FirstOrDefaultAsync(x => x.Id == typeId, cancellationToken);
            return byId is null
                ? ServiceResult<LessonType>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Вид занятия не найден.")
                : ServiceResult<LessonType>.Ok(byId);
        }

        var normalized = code?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            return ServiceResult<LessonType>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите вид занятия.");
        }

        var byCode = await _db.LessonTypes.FirstOrDefaultAsync(
            x => x.Code.ToLower() == normalized.ToLower(),
            cancellationToken);

        return byCode is null
            ? ServiceResult<LessonType>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Вид занятия не найден.")
            : ServiceResult<LessonType>.Ok(byCode);
    }
}
