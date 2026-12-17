using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class StudentGroupService
{
    private readonly ScheduleDbContext _db;

    public StudentGroupService(ScheduleDbContext db) => _db = db;

    public async Task<IReadOnlyList<StudentGroupDto>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        var items = await _db.StudentGroups.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<ServiceResult<IReadOnlyList<StudentGroup>>> ResolveManyAsync(
        string ownerId,
        IReadOnlyCollection<Guid>? ids,
        IReadOnlyCollection<string>? names,
        CancellationToken cancellationToken)
    {
        var result = new List<StudentGroup>();
        var seen = new HashSet<Guid>();

        foreach (var id in ids ?? [])
        {
            var found = _db.StudentGroups.Local.FirstOrDefault(x => x.Id == id && x.OwnerUserId == ownerId)
                        ?? await _db.StudentGroups.FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
            if (found is null)
            {
                return ServiceResult<IReadOnlyList<StudentGroup>>.Fail(
                    StatusCodes.Status400BadRequest,
                    ScheduleRules.ValidationTitle,
                    "Учебная группа не найдена.");
            }

            if (seen.Add(found.Id))
            {
                result.Add(found);
            }
        }

        foreach (var raw in names ?? [])
        {
            var trimmed = raw.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.Length > 120)
            {
                return ServiceResult<IReadOnlyList<StudentGroup>>.Fail(
                    StatusCodes.Status400BadRequest,
                    ScheduleRules.ValidationTitle,
                    "Название группы длиннее 120 символов.");
            }

            var found = _db.StudentGroups.Local.FirstOrDefault(x =>
                            x.OwnerUserId == ownerId && x.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
                        ?? await _db.StudentGroups.FirstOrDefaultAsync(
                            x => x.OwnerUserId == ownerId && x.Name.ToLower() == trimmed.ToLower(),
                            cancellationToken);
            if (found is null)
            {
                var now = DateTimeOffset.UtcNow;
                found = new StudentGroup
                {
                    Id = Guid.NewGuid(),
                    OwnerUserId = ownerId,
                    Name = trimmed,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                };
                _db.StudentGroups.Add(found);
            }

            if (seen.Add(found.Id))
            {
                result.Add(found);
            }
        }

        if (result.Count > ScheduleRules.MaxGroups)
        {
            return ServiceResult<IReadOnlyList<StudentGroup>>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                $"У занятия не больше {ScheduleRules.MaxGroups} групп.");
        }

        return ServiceResult<IReadOnlyList<StudentGroup>>.Ok(result);
    }

    private static StudentGroupDto Map(StudentGroup x) => new()
    {
        Id = x.Id,
        OwnerUserId = x.OwnerUserId,
        Name = x.Name,
        Course = x.Course,
        Faculty = x.Faculty,
        Specialty = x.Specialty,
        IsActive = x.IsActive,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };
}
