using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class SubjectService
{
    private readonly ScheduleDbContext _db;

    public SubjectService(ScheduleDbContext db) => _db = db;

    public async Task<IReadOnlyList<SubjectDto>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        var items = await _db.Subjects.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<ServiceResult<Subject>> ResolveAsync(string ownerId, Guid? id, string? name, CancellationToken cancellationToken)
    {
        if (id is Guid subjectId)
        {
            var byId = _db.Subjects.Local.FirstOrDefault(x => x.Id == subjectId && x.OwnerUserId == ownerId)
                       ?? await _db.Subjects.FirstOrDefaultAsync(x => x.Id == subjectId && x.OwnerUserId == ownerId, cancellationToken);
            return byId is null
                ? ServiceResult<Subject>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Дисциплина не найдена.")
                : ServiceResult<Subject>.Ok(byId);
        }

        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return ServiceResult<Subject>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите дисциплину.");
        }

        if (trimmed.Length > 200)
        {
            return ServiceResult<Subject>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Название дисциплины длиннее 200 символов.");
        }

        var existing = FindLocal(ownerId, trimmed)
                       ?? await _db.Subjects.FirstOrDefaultAsync(
                           x => x.OwnerUserId == ownerId && x.Name.ToLower() == trimmed.ToLower(),
                           cancellationToken);
        if (existing is not null)
        {
            return ServiceResult<Subject>.Ok(existing);
        }

        var now = DateTimeOffset.UtcNow;
        var created = new Subject
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Name = trimmed,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Subjects.Add(created);
        return ServiceResult<Subject>.Ok(created);
    }

    private Subject? FindLocal(string ownerId, string name) =>
        _db.Subjects.Local.FirstOrDefault(x =>
            x.OwnerUserId == ownerId && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static SubjectDto Map(Subject x) => new()
    {
        Id = x.Id,
        OwnerUserId = x.OwnerUserId,
        Name = x.Name,
        ShortName = x.ShortName,
        Code = x.Code,
        IsActive = x.IsActive,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };
}
