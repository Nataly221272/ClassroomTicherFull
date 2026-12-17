using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class ScheduleSettingsService
{
    private readonly ScheduleDbContext _db;

    public ScheduleSettingsService(ScheduleDbContext db) => _db = db;

    public async Task<ScheduleSettingsDto> ReadAsync(string ownerId, CancellationToken cancellationToken)
    {
        var origin = await GetOriginAsync(ownerId, cancellationToken);
        return new ScheduleSettingsDto { AcademicWeekStart = origin };
    }

    public async Task<DateOnly?> GetOriginAsync(string ownerId, CancellationToken cancellationToken)
    {
        var local = _db.ScheduleSettings.Local.FirstOrDefault(x => x.OwnerUserId == ownerId);
        if (local is not null)
        {
            return local.AcademicWeekStart;
        }

        return await _db.ScheduleSettings
            .Where(x => x.OwnerUserId == ownerId)
            .Select(x => (DateOnly?)x.AcademicWeekStart)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task UpsertAsync(string ownerId, DateOnly academicWeekStart, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var row = _db.ScheduleSettings.Local.FirstOrDefault(x => x.OwnerUserId == ownerId)
                  ?? await _db.ScheduleSettings.FirstOrDefaultAsync(x => x.OwnerUserId == ownerId, cancellationToken);
        if (row is null)
        {
            _db.ScheduleSettings.Add(new ScheduleSettings
            {
                Id = Guid.NewGuid(),
                OwnerUserId = ownerId,
                AcademicWeekStart = academicWeekStart,
                UpdatedAt = now
            });
            return;
        }

        row.AcademicWeekStart = academicWeekStart;
        row.UpdatedAt = now;
    }

    public async Task<ServiceResult<ScheduleSettingsDto>> SaveAsync(
        string ownerId,
        DateOnly academicWeekStart,
        CancellationToken cancellationToken)
    {
        if (academicWeekStart == default)
        {
            return ServiceResult<ScheduleSettingsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                "Укажите исходную дату учебной недели.");
        }

        await UpsertAsync(ownerId, academicWeekStart, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ScheduleSettingsDto>.Ok(new ScheduleSettingsDto { AcademicWeekStart = academicWeekStart });
    }
}
