using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class ClassroomService
{
    private readonly ScheduleDbContext _db;

    public ClassroomService(ScheduleDbContext db) => _db = db;

    public async Task<IReadOnlyList<ClassroomDto>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        var items = await _db.Classrooms.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId)
            .OrderBy(x => x.Building)
            .ThenBy(x => x.Room)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<ServiceResult<Classroom>> ResolveAsync(
        string ownerId,
        Guid? id,
        string? room,
        string? building,
        CancellationToken cancellationToken)
    {
        if (id is Guid classroomId)
        {
            var byId = _db.Classrooms.Local.FirstOrDefault(x => x.Id == classroomId && x.OwnerUserId == ownerId)
                       ?? await _db.Classrooms.FirstOrDefaultAsync(x => x.Id == classroomId && x.OwnerUserId == ownerId, cancellationToken);
            return byId is null
                ? ServiceResult<Classroom>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Аудитория не найдена.")
                : ServiceResult<Classroom>.Ok(byId);
        }

        var roomName = room?.Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            return ServiceResult<Classroom>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите аудиторию.");
        }

        if (roomName.Length > 80)
        {
            return ServiceResult<Classroom>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Номер аудитории длиннее 80 символов.");
        }

        var buildingName = string.IsNullOrWhiteSpace(building) ? string.Empty : building.Trim();
        if (buildingName.Length > 120)
        {
            return ServiceResult<Classroom>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Название корпуса длиннее 120 символов.");
        }

        var existing = _db.Classrooms.Local.FirstOrDefault(x => SamePlace(x, ownerId, buildingName, roomName))
                       ?? await _db.Classrooms.FirstOrDefaultAsync(
                           x => x.OwnerUserId == ownerId
                                && (x.Building ?? string.Empty).ToLower() == buildingName.ToLower()
                                && x.Room.ToLower() == roomName.ToLower(),
                           cancellationToken);
        if (existing is not null)
        {
            return ServiceResult<Classroom>.Ok(existing);
        }

        var now = DateTimeOffset.UtcNow;
        var created = new Classroom
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Building = buildingName,
            Room = roomName,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        _db.Classrooms.Add(created);
        return ServiceResult<Classroom>.Ok(created);
    }

    private static bool SamePlace(Classroom x, string ownerId, string building, string room) =>
        x.OwnerUserId == ownerId
        && string.Equals(x.Building ?? string.Empty, building, StringComparison.OrdinalIgnoreCase)
        && string.Equals(x.Room, room, StringComparison.OrdinalIgnoreCase);

    private static ClassroomDto Map(Classroom x) => new()
    {
        Id = x.Id,
        OwnerUserId = x.OwnerUserId,
        Building = string.IsNullOrEmpty(x.Building) ? null : x.Building,
        Room = x.Room,
        Capacity = x.Capacity,
        IsActive = x.IsActive,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };
}
