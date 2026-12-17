using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.Data;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed partial class LessonService
{
    private readonly ScheduleDbContext _db;
    private readonly SubjectService _subjects;
    private readonly LessonTypeService _types;
    private readonly ClassroomService _classrooms;
    private readonly StudentGroupService _groups;
    private readonly BellScheduleService _bells;
    private readonly LessonChangeHistoryService _history;
    private readonly ScheduleSettingsService _settings;

    public LessonService(
        ScheduleDbContext db,
        SubjectService subjects,
        LessonTypeService types,
        ClassroomService classrooms,
        StudentGroupService groups,
        BellScheduleService bells,
        LessonChangeHistoryService history,
        ScheduleSettingsService settings)
    {
        _db = db;
        _subjects = subjects;
        _types = types;
        _classrooms = classrooms;
        _groups = groups;
        _bells = bells;
        _history = history;
        _settings = settings;
    }

    public Task<ServiceResult<IReadOnlyList<LessonDto>>> ListTodayAsync(
        string ownerId,
        int offsetMinutes,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        if (offsetMinutes is < -840 or > 840)
        {
            return Task.FromResult(FailList("Смещение времени должно быть от −840 до 840 минут."));
        }

        var local = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(offsetMinutes));
        var today = DateOnly.FromDateTime(local.DateTime);
        return ListRangeAsync(ownerId, today, today, filter, cancellationToken);
    }

    public Task<ServiceResult<IReadOnlyList<LessonDto>>> ListDayAsync(
        string ownerId,
        DateOnly? date,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        if (date is null)
        {
            return Task.FromResult(FailList("Укажите дату дня."));
        }

        return ListRangeAsync(ownerId, date.Value, date.Value, filter, cancellationToken);
    }

    public Task<ServiceResult<IReadOnlyList<LessonDto>>> ListWeekAsync(
        string ownerId,
        DateOnly? date,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        if (date is null)
        {
            return Task.FromResult(FailList("Укажите дату недели."));
        }

        var delta = ((int)date.Value.DayOfWeek + 6) % 7;
        var monday = date.Value.AddDays(-delta);
        return ListRangeAsync(ownerId, monday, monday.AddDays(6), filter, cancellationToken);
    }

    public Task<ServiceResult<IReadOnlyList<LessonDto>>> ListPeriodAsync(
        string ownerId,
        DateOnly? from,
        DateOnly? to,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        if (from is null || to is null)
        {
            return Task.FromResult(FailList("Укажите начало и конец периода."));
        }

        if (to < from)
        {
            return Task.FromResult(FailList("Конец периода раньше начала."));
        }

        if (to.Value.DayNumber - from.Value.DayNumber > ScheduleRules.MaxPeriodDays)
        {
            return Task.FromResult(FailList($"Период длиннее {ScheduleRules.MaxPeriodDays} дней."));
        }

        return ListRangeAsync(ownerId, from.Value, to.Value, filter, cancellationToken);
    }

    public async Task<ServiceResult<LessonDto?>> GetNextAsync(
        string ownerId,
        DateTimeOffset? from,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        var statusError = StatusError(filter.Status);
        if (statusError is not null)
        {
            return ServiceResult<LessonDto?>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, statusError);
        }

        var moment = from ?? DateTimeOffset.UtcNow;
        var query = ApplyFilter(
            ReadQuery().Where(x =>
                x.OwnerUserId == ownerId
                && x.Status == LessonStatuses.Scheduled
                && x.StartsAt != null
                && x.StartsAt >= moment),
            filter);

        var lesson = await query.OrderBy(x => x.StartsAt).FirstOrDefaultAsync(cancellationToken);
        return ServiceResult<LessonDto?>.Ok(lesson is null ? null : LessonMapper.ToDto(lesson));
    }

    public async Task<ServiceResult<LessonDto>> GetAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var lesson = await ReadQuery().FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
        return lesson is null
            ? ServiceResult<LessonDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Занятие не найдено.")
            : ServiceResult<LessonDto>.Ok(LessonMapper.ToDto(lesson));
    }

    public async Task<ServiceResult<LessonDto>> CreateAsync(string ownerId, CreateLessonRequest request, CancellationToken cancellationToken)
    {
        var prepared = await PrepareNewAsync(ownerId, request, cancellationToken);
        if (!prepared.IsSuccess || prepared.Value is null)
        {
            return ServiceResult<LessonDto>.Fail(prepared.StatusCode, prepared.Title ?? ScheduleRules.ValidationTitle, prepared.Detail ?? "Не удалось создать занятие.");
        }

        var lesson = prepared.Value;
        var conflicts = await FindConflictsAsync(ownerId, lesson.StartsAt!.Value, lesson.EndsAt!.Value, lesson.Id, [], cancellationToken);
        if (conflicts.Count > 0 && !request.ConfirmConflicts)
        {
            return ConflictResult<LessonDto>(conflicts);
        }

        _history.Stage(lesson, lesson.Id, ownerId, ChangeTypes.Created, "Занятие создано.", null, LessonMapper.ToJson(lesson));
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<LessonDto>.Created(LessonMapper.ToDto(lesson));
    }


    public Task<ServiceResult<LessonDto>> CancelAsync(string ownerId, Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(ownerId, id, LessonStatuses.Cancelled, ChangeTypes.Cancelled, "Занятие отменено.", allowFromCompleted: true, cancellationToken);

    public Task<ServiceResult<LessonDto>> CompleteAsync(string ownerId, Guid id, CancellationToken cancellationToken) =>
        ChangeStatusAsync(ownerId, id, LessonStatuses.Completed, ChangeTypes.Completed, "Занятие завершено.", allowFromCompleted: false, cancellationToken);

    public async Task<ServiceResult<ConflictCheckDto>> CheckConflictsAsync(
        string ownerId,
        ConflictCheckRequest request,
        CancellationToken cancellationToken)
    {
        var slotError = SlotError(request.StartsAt, request.EndsAt);
        if (slotError is not null)
        {
            return ServiceResult<ConflictCheckDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, slotError);
        }

        var conflicts = await FindConflictsAsync(ownerId, request.StartsAt, request.EndsAt, request.ExcludeLessonId, [], cancellationToken);
        return ServiceResult<ConflictCheckDto>.Ok(new ConflictCheckDto
        {
            HasConflict = conflicts.Count > 0,
            Lessons = conflicts.Select(LessonMapper.ToDto).ToList()
        });
    }

    public async Task<ServiceResult<Lesson>> PrepareNewAsync(string ownerId, CreateLessonRequest request, CancellationToken cancellationToken)
    {
        var slot = await ResolveImportSlotAsync(ownerId, request, cancellationToken);
        if (!slot.IsSuccess || slot.Value is null)
        {
            return ServiceResult<Lesson>.Fail(slot.StatusCode, slot.Title ?? ScheduleRules.ValidationTitle, slot.Detail ?? "Не удалось создать занятие.");
        }

        var externalId = CleanExternal(request.ExternalId);
        if (externalId is not null)
        {
            var taken = await FindByExternalIdAsync(ownerId, externalId, cancellationToken);
            if (taken.Count > 0)
            {
                return ServiceResult<Lesson>.Fail(
                    StatusCodes.Status409Conflict,
                    ScheduleRules.ConflictTitle,
                    "Занятие с таким внешним идентификатором уже есть.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var lesson = new Lesson
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Status = LessonStatuses.Scheduled,
            CreatedAt = now,
            UpdatedAt = now
        };
        ApplyImportSlot(lesson, slot.Value, CleanExternal(request.ExternalId), importedAt: null, now);
        _db.Lessons.Add(lesson);
        return ServiceResult<Lesson>.Ok(lesson);
    }

    public async Task<ServiceResult<ImportSlot>> ResolveImportSlotAsync(
        string ownerId,
        CreateLessonRequest request,
        CancellationToken cancellationToken)
    {
        if (request.LessonDate == default)
        {
            return ServiceResult<ImportSlot>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите дату занятия.");
        }

        var externalError = ExternalIdError(request.ExternalId);
        if (externalError is not null)
        {
            return ServiceResult<ImportSlot>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, externalError);
        }

        var textError = TextError(request.Topic, request.Notes);
        if (textError is not null)
        {
            return ServiceResult<ImportSlot>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, textError);
        }

        var subject = await _subjects.ResolveAsync(ownerId, request.SubjectId, request.SubjectName, cancellationToken);
        if (!subject.IsSuccess || subject.Value is null)
        {
            return ServiceResult<ImportSlot>.Fail(subject.StatusCode, subject.Title ?? ScheduleRules.ValidationTitle, subject.Detail ?? "Дисциплина не найдена.");
        }

        var type = await _types.ResolveAsync(request.LessonTypeId, request.LessonTypeCode, cancellationToken);
        if (!type.IsSuccess || type.Value is null)
        {
            return ServiceResult<ImportSlot>.Fail(type.StatusCode, type.Title ?? ScheduleRules.ValidationTitle, type.Detail ?? "Вид занятия не найден.");
        }

        var classroom = await _classrooms.ResolveAsync(ownerId, request.ClassroomId, request.Room, request.Building, cancellationToken);
        if (!classroom.IsSuccess || classroom.Value is null)
        {
            return ServiceResult<ImportSlot>.Fail(classroom.StatusCode, classroom.Title ?? ScheduleRules.ValidationTitle, classroom.Detail ?? "Аудитория не найдена.");
        }

        var groups = await _groups.ResolveManyAsync(ownerId, request.GroupIds, request.GroupNames, cancellationToken);
        if (!groups.IsSuccess || groups.Value is null)
        {
            return ServiceResult<ImportSlot>.Fail(groups.StatusCode, groups.Title ?? ScheduleRules.ValidationTitle, groups.Detail ?? "Группа не найдена.");
        }

        var provisionalStart = request.StartsAt;
        var provisionalEnd = request.EndsAt;
        var bell = await _bells.FindAsync(ownerId, request.BellScheduleId, request.PairNumber, cancellationToken);
        if (!bell.IsSuccess)
        {
            return ServiceResult<ImportSlot>.Fail(bell.StatusCode, bell.Title ?? ScheduleRules.ValidationTitle, bell.Detail ?? "Пара не найдена в расписании звонков.");
        }

        if (bell.Value is not null)
        {
            var offset = TimeSpan.FromMinutes(request.UtcOffsetMinutes);
            provisionalStart = new DateTimeOffset(request.LessonDate.ToDateTime(bell.Value.StartsAt), offset);
            provisionalEnd = new DateTimeOffset(request.LessonDate.ToDateTime(bell.Value.EndsAt), offset);
        }

        if (provisionalStart is null || provisionalEnd is null)
        {
            return ServiceResult<ImportSlot>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите время занятия или звонок.");
        }

        var slotError = SlotError(provisionalStart.Value, provisionalEnd.Value);
        if (slotError is not null)
        {
            return ServiceResult<ImportSlot>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, slotError);
        }

        return ServiceResult<ImportSlot>.Ok(new ImportSlot
        {
            Subject = subject.Value,
            Type = type.Value,
            Classroom = classroom.Value,
            Groups = groups.Value,
            Bell = bell.Value,
            Date = request.LessonDate,
            Start = provisionalStart.Value,
            End = provisionalEnd.Value,
            Topic = CleanOptional(request.Topic),
            Notes = CleanOptional(request.Notes)
        });
    }

    public async Task<IReadOnlyList<Lesson>> FindByExternalIdAsync(string ownerId, string externalId, CancellationToken cancellationToken)
    {
        var stored = await TrackedQuery()
            .Where(x => x.OwnerUserId == ownerId && x.ExternalId == externalId)
            .ToListAsync(cancellationToken);
        var local = _db.Lessons.Local
            .Where(x => x.OwnerUserId == ownerId
                        && x.ExternalId == externalId
                        && _db.Entry(x).State is not (EntityState.Detached or EntityState.Deleted))
            .ToList();
        return stored.Concat(local).GroupBy(x => x.Id).Select(x => x.First()).ToList();
    }

    public void ApplyImportSlot(Lesson lesson, ImportSlot slot, string? externalId, DateTimeOffset? importedAt, DateTimeOffset now)
    {
        lesson.Subject = slot.Subject;
        lesson.SubjectId = slot.Subject.Id;
        lesson.LessonType = slot.Type;
        lesson.LessonTypeId = slot.Type.Id;
        lesson.Classroom = slot.Classroom;
        lesson.ClassroomId = slot.Classroom.Id;
        lesson.BellSchedule = slot.Bell;
        lesson.BellScheduleId = slot.Bell is null || slot.Bell.Id == 0 ? null : slot.Bell.Id;
        lesson.LessonDate = slot.Date;
        lesson.StartsAt = slot.Start;
        lesson.EndsAt = slot.End;
        lesson.Topic = slot.Topic;
        lesson.Notes = slot.Notes;
        if (externalId is not null)
        {
            lesson.ExternalId = externalId;
        }

        if (importedAt is not null)
        {
            lesson.ImportedAt = importedAt;
            lesson.ManuallyEditedAt = null;
        }

        lesson.UpdatedAt = now;
        ReplaceGroups(lesson, slot.Groups);
    }

    public static bool SameImport(Lesson lesson, ImportSlot slot, string externalId)
    {
        var currentGroups = lesson.LessonGroups.Select(x => x.StudentGroupId).OrderBy(x => x).ToArray();
        var nextGroups = slot.Groups.Select(x => x.Id).OrderBy(x => x).ToArray();
        var bellId = slot.Bell is null || slot.Bell.Id == 0 ? null : (int?)slot.Bell.Id;
        return lesson.ExternalId == externalId
               && lesson.SubjectId == slot.Subject.Id
               && lesson.LessonTypeId == slot.Type.Id
               && lesson.ClassroomId == slot.Classroom.Id
               && lesson.BellScheduleId == bellId
               && lesson.LessonDate == slot.Date
               && lesson.StartsAt == slot.Start
               && lesson.EndsAt == slot.End
               && lesson.Topic == slot.Topic
               && lesson.Notes == slot.Notes
               && currentGroups.SequenceEqual(nextGroups);
    }

    public static bool IsManuallyProtected(Lesson lesson) =>
        lesson.ManuallyEditedAt is DateTimeOffset edited
        && (lesson.ImportedAt is null || edited > lesson.ImportedAt);

    public static string? CleanExternal(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    public async Task<IReadOnlyList<Lesson>> FindConflictsAsync(
        string ownerId,
        DateTimeOffset start,
        DateTimeOffset end,
        Guid? excludeLessonId,
        IReadOnlyCollection<Lesson> pending,
        CancellationToken cancellationToken,
        IReadOnlyCollection<Guid>? alsoExclude = null)
    {
        var excluded = new List<Guid>();
        if (excludeLessonId is Guid one)
        {
            excluded.Add(one);
        }

        if (alsoExclude is not null)
        {
            excluded.AddRange(alsoExclude);
        }

        var excludedIds = excluded.Distinct().ToArray();
        var storedQuery = ReadQuery()
            .Where(x => x.OwnerUserId == ownerId)
            .Where(x => x.Status == LessonStatuses.Scheduled || x.Status == LessonStatuses.Completed)
            .Where(x => x.StartsAt != null && x.EndsAt != null)
            .Where(x => x.StartsAt < end && x.EndsAt > start);
        if (excludedIds.Length > 0)
        {
            storedQuery = storedQuery.Where(x => !excludedIds.Contains(x.Id));
        }

        var stored = await storedQuery.ToListAsync(cancellationToken);

        var extra = pending.Where(x =>
            !excludedIds.Contains(x.Id)
            && LessonStatuses.BlocksTime(x.Status)
            && x.StartsAt != null
            && x.EndsAt != null
            && x.StartsAt < end
            && x.EndsAt > start);

        return stored
            .Concat(extra)
            .GroupBy(x => x.Id)
            .Select(x => x.First())
            .OrderBy(x => x.StartsAt)
            .ToList();
    }

    private async Task<ServiceResult<IReadOnlyList<LessonDto>>> ListRangeAsync(
        string ownerId,
        DateOnly from,
        DateOnly to,
        LessonFilter filter,
        CancellationToken cancellationToken)
    {
        var statusError = StatusError(filter.Status);
        if (statusError is not null)
        {
            return FailList(statusError);
        }

        var query = ApplyFilter(
            ReadQuery().Where(x => x.OwnerUserId == ownerId && x.LessonDate >= from && x.LessonDate <= to),
            filter);

        var items = await query
            .OrderBy(x => x.LessonDate)
            .ThenBy(x => x.StartsAt)
            .ThenBy(x => x.Subject.Name)
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<LessonDto>>.Ok(items.Select(LessonMapper.ToDto).ToList());
    }

    private async Task<ServiceResult<LessonDto>> ChangeStatusAsync(
        string ownerId,
        Guid id,
        string status,
        string changeType,
        string summary,
        bool allowFromCompleted,
        CancellationToken cancellationToken)
    {
        var lesson = await TrackedQuery().FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
        if (lesson is null)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Занятие не найдено.");
        }

        if (lesson.Status == status)
        {
            return ServiceResult<LessonDto>.Ok(LessonMapper.ToDto(lesson));
        }

        if (!allowFromCompleted && lesson.Status == LessonStatuses.Cancelled)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Отменённое занятие нельзя завершить.");
        }

        if (!allowFromCompleted && lesson.Status == LessonStatuses.Completed)
        {
            return ServiceResult<LessonDto>.Ok(LessonMapper.ToDto(lesson));
        }

        var previous = LessonMapper.ToJson(lesson);
        lesson.Status = status;
        lesson.ManuallyEditedAt = DateTimeOffset.UtcNow;
        lesson.UpdatedAt = DateTimeOffset.UtcNow;
        _history.Stage(lesson, lesson.Id, ownerId, changeType, summary, previous, LessonMapper.ToJson(lesson));
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<LessonDto>.Ok(LessonMapper.ToDto(lesson));
    }

    private IQueryable<Lesson> ReadQuery() =>
        _db.Lessons.AsNoTracking()
            .Include(x => x.Subject)
            .Include(x => x.LessonType)
            .Include(x => x.Classroom)
            .Include(x => x.BellSchedule)
            .Include(x => x.LessonGroups)
            .ThenInclude(x => x.StudentGroup);

    private IQueryable<Lesson> TrackedQuery() =>
        _db.Lessons
            .Include(x => x.Subject)
            .Include(x => x.LessonType)
            .Include(x => x.Classroom)
            .Include(x => x.BellSchedule)
            .Include(x => x.LessonGroups)
            .ThenInclude(x => x.StudentGroup);

    private static IQueryable<Lesson> ApplyFilter(IQueryable<Lesson> query, LessonFilter filter)
    {
        if (filter.SubjectId is Guid subjectId)
        {
            query = query.Where(x => x.SubjectId == subjectId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Subject))
        {
            var value = filter.Subject.Trim().ToLower();
            query = query.Where(x => x.Subject.Name.ToLower().Contains(value));
        }

        if (filter.GroupId is Guid groupId)
        {
            query = query.Where(x => x.LessonGroups.Any(g => g.StudentGroupId == groupId));
        }

        if (!string.IsNullOrWhiteSpace(filter.Group))
        {
            var value = filter.Group.Trim().ToLower();
            query = query.Where(x => x.LessonGroups.Any(g => g.StudentGroup.Name.ToLower().Contains(value)));
        }

        if (filter.LessonTypeId is int typeId)
        {
            query = query.Where(x => x.LessonTypeId == typeId);
        }

        if (!string.IsNullOrWhiteSpace(filter.LessonType))
        {
            var value = filter.LessonType.Trim().ToLower();
            query = query.Where(x => x.LessonType.Code.ToLower().Contains(value) || x.LessonType.Name.ToLower().Contains(value));
        }

        if (filter.ClassroomId is Guid classroomId)
        {
            query = query.Where(x => x.ClassroomId == classroomId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Classroom))
        {
            var value = filter.Classroom.Trim().ToLower();
            query = query.Where(x => x.Classroom.Room.ToLower().Contains(value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query = query.Where(x => x.Status == filter.Status);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var value = filter.Search.Trim().ToLower();
            query = query.Where(x =>
                x.Subject.Name.ToLower().Contains(value)
                || (x.Topic != null && x.Topic.ToLower().Contains(value))
                || (x.Notes != null && x.Notes.ToLower().Contains(value))
                || x.Classroom.Room.ToLower().Contains(value)
                || x.LessonGroups.Any(g => g.StudentGroup.Name.ToLower().Contains(value)));
        }

        return query;
    }

    private static void ReplaceGroups(Lesson lesson, IReadOnlyList<StudentGroup> groups)
    {
        lesson.LessonGroups.Clear();
        foreach (var group in groups)
        {
            lesson.LessonGroups.Add(new LessonGroup
            {
                Lesson = lesson,
                LessonId = lesson.Id,
                StudentGroup = group,
                StudentGroupId = group.Id
            });
        }
    }

    private static string? SlotError(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
        {
            return "Время конца должно быть позже начала.";
        }

        if (end - start > ScheduleRules.MaxDuration)
        {
            return "Занятие длиннее 12 часов.";
        }

        return null;
    }

    private static string? ExternalIdError(string? value)
    {
        var trimmed = value?.Trim();
        return trimmed is not null && trimmed.Length > 128
            ? "Внешний идентификатор длиннее 128 символов."
            : null;
    }

    private static string? TextError(string? topic, string? notes)
    {
        if (topic is not null && topic.Trim().Length > 300)
        {
            return "Тема длиннее 300 символов.";
        }

        if (notes is not null && notes.Trim().Length > 1000)
        {
            return "Заметка длиннее 1000 символов.";
        }

        return null;
    }

    private static string? StatusError(string? status)
    {
        if (string.IsNullOrWhiteSpace(status) || LessonStatuses.All.Contains(status))
        {
            return null;
        }

        return "Неизвестный статус. Допустимы Scheduled, Cancelled и Completed.";
    }

    private static string? CleanOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static ServiceResult<T> ConflictResult<T>(IReadOnlyList<Lesson> conflicts)
    {
        var distinct = LessonMapper.Distinct(conflicts);
        return ServiceResult<T>.Conflict(LessonMapper.ConflictDetailList(distinct), distinct.Select(LessonMapper.ToDto).ToList());
    }

    private static ServiceResult<IReadOnlyList<LessonDto>> FailList(string detail) =>
        ServiceResult<IReadOnlyList<LessonDto>>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, detail);
}
