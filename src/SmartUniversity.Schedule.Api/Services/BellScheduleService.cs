using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class BellScheduleService
{
    private readonly ScheduleDbContext _db;

    public BellScheduleService(ScheduleDbContext db) => _db = db;

    public async Task<IReadOnlyList<BellScheduleDto>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        var items = await _db.BellSchedules.AsNoTracking()
            .Where(x => x.OwnerUserId == ownerId)
            .OrderBy(x => x.PairNumber)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<ServiceResult<BellScheduleDto>> CreateAsync(
        string ownerId,
        SaveBellScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var error = Validate(request);
        if (error is not null)
        {
            return ServiceResult<BellScheduleDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, error);
        }

        var existing = await _db.BellSchedules.AnyAsync(
            x => x.OwnerUserId == ownerId && x.PairNumber == request.PairNumber,
            cancellationToken);
        if (existing)
        {
            return ServiceResult<BellScheduleDto>.Fail(StatusCodes.Status409Conflict, "Пара уже существует", "Пара с таким номером уже есть.");
        }

        var created = new BellSchedule
        {
            OwnerUserId = ownerId,
            PairNumber = request.PairNumber,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            Name = CleanName(request.Name),
            IsActive = true
        };
        _db.BellSchedules.Add(created);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<BellScheduleDto>.Created(Map(created));
    }

    public async Task<ServiceResult<BellScheduleDto>> UpdateAsync(
        string ownerId,
        int id,
        SaveBellScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var error = Validate(request);
        if (error is not null)
        {
            return ServiceResult<BellScheduleDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, error);
        }

        var bell = await _db.BellSchedules.FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
        if (bell is null)
        {
            return ServiceResult<BellScheduleDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Пара не найдена.");
        }

        var taken = await _db.BellSchedules.AnyAsync(
            x => x.OwnerUserId == ownerId && x.PairNumber == request.PairNumber && x.Id != id,
            cancellationToken);
        if (taken)
        {
            return ServiceResult<BellScheduleDto>.Fail(StatusCodes.Status409Conflict, "Пара уже существует", "Пара с таким номером уже есть.");
        }

        bell.PairNumber = request.PairNumber;
        bell.StartsAt = request.StartsAt;
        bell.EndsAt = request.EndsAt;
        bell.Name = CleanName(request.Name);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<BellScheduleDto>.Ok(Map(bell));
    }

    public async Task<ServiceResult<BellSchedule?>> FindAsync(
        string ownerId,
        int? id,
        short? pairNumber,
        CancellationToken cancellationToken)
    {
        if (id is null && pairNumber is null)
        {
            return ServiceResult<BellSchedule?>.Ok(null);
        }

        if (id is int bellId)
        {
            var byId = _db.BellSchedules.Local.FirstOrDefault(x => x.Id == bellId && x.OwnerUserId == ownerId)
                       ?? await _db.BellSchedules.FirstOrDefaultAsync(x => x.Id == bellId && x.OwnerUserId == ownerId, cancellationToken);
            return byId is null
                ? Missing()
                : ServiceResult<BellSchedule?>.Ok(byId);
        }

        if (pairNumber <= 0)
        {
            return ServiceResult<BellSchedule?>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Номер пары должен быть больше нуля.");
        }

        var existing = _db.BellSchedules.Local.FirstOrDefault(x => x.OwnerUserId == ownerId && x.PairNumber == pairNumber)
                       ?? await _db.BellSchedules.FirstOrDefaultAsync(
                           x => x.OwnerUserId == ownerId && x.PairNumber == pairNumber,
                           cancellationToken);
        return existing is null ? Missing() : ServiceResult<BellSchedule?>.Ok(existing);
    }

    private static ServiceResult<BellSchedule?> Missing() =>
        ServiceResult<BellSchedule?>.Fail(
            StatusCodes.Status400BadRequest,
            ScheduleRules.ValidationTitle,
            "Пара не найдена в расписании звонков.");

    private static string? Validate(SaveBellScheduleRequest request)
    {
        if (request.PairNumber <= 0)
        {
            return "Номер пары должен быть больше нуля.";
        }

        if (request.EndsAt <= request.StartsAt)
        {
            return "Время конца пары должно быть позже начала.";
        }

        if (request.Name is not null && request.Name.Trim().Length > 50)
        {
            return "Название пары длиннее 50 символов.";
        }

        return null;
    }

    private static string? CleanName(string? name)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static BellScheduleDto Map(BellSchedule x) => new()
    {
        Id = x.Id,
        OwnerUserId = x.OwnerUserId,
        PairNumber = x.PairNumber,
        StartsAt = x.StartsAt,
        EndsAt = x.EndsAt,
        Name = x.Name,
        IsActive = x.IsActive
    };
}
