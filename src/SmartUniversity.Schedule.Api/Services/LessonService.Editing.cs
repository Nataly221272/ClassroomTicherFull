using Microsoft.EntityFrameworkCore;
using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed partial class LessonService
{
    public async Task<ServiceResult<LessonDto>> UpdateAsync(string ownerId, Guid id, UpdateLessonRequest request, CancellationToken cancellationToken)
    {
        var lesson = await TrackedQuery().FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
        if (lesson is null)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Занятие не найдено.");
        }

        if (request.ApplyToSeries && lesson.SeriesId is null)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Занятие не входит в серию.");
        }

        if (request.StartsAt is not null ^ request.EndsAt is not null)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите и начало, и конец занятия.");
        }

        var targets = request.ApplyToSeries
            ? await TrackedQuery().Where(x => x.OwnerUserId == ownerId && x.SeriesId == lesson.SeriesId).ToListAsync(cancellationToken)
            : new List<Lesson> { lesson };
        if (targets.All(x => x.Id != lesson.Id))
        {
            targets.Add(lesson);
        }

        var bellRequested = request.BellScheduleId is not null || request.PairNumber is not null;
        BellSchedule? requestedBell = null;
        if (bellRequested)
        {
            var foundBell = await _bells.FindAsync(ownerId, request.BellScheduleId, request.PairNumber, cancellationToken);
            if (!foundBell.IsSuccess || foundBell.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(foundBell.StatusCode, foundBell.Title ?? ScheduleRules.ValidationTitle, foundBell.Detail ?? "Пара не найдена в расписании звонков.");
            }

            requestedBell = foundBell.Value;
        }

        ServiceResult<Subject>? sharedSubject = null;
        if (request.SubjectId is not null || !string.IsNullOrWhiteSpace(request.SubjectName))
        {
            sharedSubject = await _subjects.ResolveAsync(ownerId, request.SubjectId, request.SubjectName, cancellationToken);
            if (!sharedSubject.IsSuccess || sharedSubject.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(sharedSubject.StatusCode, sharedSubject.Title ?? ScheduleRules.ValidationTitle, sharedSubject.Detail ?? "Дисциплина не найдена.");
            }
        }

        ServiceResult<LessonType>? sharedType = null;
        if (request.LessonTypeId is not null || !string.IsNullOrWhiteSpace(request.LessonTypeCode))
        {
            sharedType = await _types.ResolveAsync(request.LessonTypeId, request.LessonTypeCode, cancellationToken);
            if (!sharedType.IsSuccess || sharedType.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(sharedType.StatusCode, sharedType.Title ?? ScheduleRules.ValidationTitle, sharedType.Detail ?? "Вид занятия не найден.");
            }
        }

        ServiceResult<Classroom>? sharedClassroom = null;
        if (request.ClassroomId is not null || !string.IsNullOrWhiteSpace(request.Room))
        {
            sharedClassroom = await _classrooms.ResolveAsync(ownerId, request.ClassroomId, request.Room, request.Building, cancellationToken);
            if (!sharedClassroom.IsSuccess || sharedClassroom.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(sharedClassroom.StatusCode, sharedClassroom.Title ?? ScheduleRules.ValidationTitle, sharedClassroom.Detail ?? "Аудитория не найдена.");
            }
        }

        IReadOnlyList<StudentGroup>? sharedGroups = null;
        if (request.GroupIds is not null || request.GroupNames is not null)
        {
            var resolvedGroups = await _groups.ResolveManyAsync(ownerId, request.GroupIds, request.GroupNames, cancellationToken);
            if (!resolvedGroups.IsSuccess || resolvedGroups.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(resolvedGroups.StatusCode, resolvedGroups.Title ?? ScheduleRules.ValidationTitle, resolvedGroups.Detail ?? "Группа не найдена.");
            }

            sharedGroups = resolvedGroups.Value;
        }

        var exclude = targets.Select(x => x.Id).ToArray();
        var plans = new List<LessonUpdatePlan>();
        var conflicts = new List<Lesson>();
        foreach (var target in targets)
        {
            var planned = PlanUpdate(target, request, requestedBell, sharedSubject?.Value, sharedType?.Value, sharedClassroom?.Value, sharedGroups);
            if (!planned.IsSuccess || planned.Value is null)
            {
                return ServiceResult<LessonDto>.Fail(planned.StatusCode, planned.Title ?? ScheduleRules.ValidationTitle, planned.Detail ?? "Не удалось изменить занятие.");
            }

            if (LessonStatuses.BlocksTime(target.Status))
            {
                conflicts.AddRange(await FindConflictsAsync(
                    ownerId,
                    planned.Value.Start,
                    planned.Value.End,
                    null,
                    [],
                    cancellationToken,
                    exclude));
            }

            plans.Add(planned.Value);
        }

        var distinct = LessonMapper.Distinct(conflicts);
        if (distinct.Count > 0 && !request.ConfirmConflicts)
        {
            return ConflictResult<LessonDto>(distinct);
        }

        foreach (var plan in plans)
        {
            var previous = LessonMapper.ToJson(plan.Lesson);
            ApplyUpdate(plan);
            var updated = LessonMapper.ToJson(plan.Lesson);
            if (previous == updated)
            {
                continue;
            }

            var changeType = request.ApplyToSeries
                ? ChangeTypes.SeriesUpdated
                : plan.Moved ? ChangeTypes.Rescheduled : ChangeTypes.Updated;
            var summary = changeType switch
            {
                ChangeTypes.SeriesUpdated => "Серия изменена.",
                ChangeTypes.Rescheduled => "Перенос занятия.",
                _ => "Занятие изменено."
            };
            plan.Lesson.ManuallyEditedAt = DateTimeOffset.UtcNow;
            _history.Stage(plan.Lesson, plan.Lesson.Id, ownerId, changeType, summary, previous, updated);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<LessonDto>.Ok(LessonMapper.ToDto(targets.First(x => x.Id == id)));
    }

    public async Task<ServiceResult<LessonDto>> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var lesson = await TrackedQuery().FirstOrDefaultAsync(x => x.Id == id && x.OwnerUserId == ownerId, cancellationToken);
        if (lesson is null)
        {
            return ServiceResult<LessonDto>.Fail(StatusCodes.Status404NotFound, ScheduleRules.NotFoundTitle, "Занятие не найдено.");
        }

        var previous = LessonMapper.ToJson(lesson);
        var linked = await _db.LessonChangeHistory.Where(x => x.LessonId == lesson.Id).ToListAsync(cancellationToken);
        foreach (var row in linked)
        {
            row.Lesson = null;
            row.LessonId = null;
        }

        _history.Stage(null, lesson.Id, ownerId, ChangeTypes.Deleted, "Занятие удалено.", previous, null);
        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<LessonDto>.NoContent();
    }

    public async Task<ServiceResult<RecurringLessonsDto>> CreateRecurringAsync(
        string ownerId,
        RecurringLessonRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ValidFrom == default || request.ValidTo == default)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите период повторения.");
        }

        if (request.ValidTo < request.ValidFrom)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Конец периода раньше начала.");
        }

        if (request.ValidTo.DayNumber - request.ValidFrom.DayNumber > ScheduleRules.MaxRecurringDays)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                $"Период повторения длиннее {ScheduleRules.MaxRecurringDays} дней.");
        }

        if (request.UtcOffsetMinutes is < -840 or > 840)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Смещение времени должно быть от −840 до 840 минут.");
        }

        var repeat = RecurrenceKinds.Canonical(request.Repeat);
        if (repeat is null)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                "Повтор: Weekly, Biweekly, Numerator или Denominator.");
        }

        var dayNumbers = request.DaysOfWeek is { Count: > 0 } ? request.DaysOfWeek : [request.DayOfWeek];
        if (dayNumbers.Any(x => x is < 0 or > 6))
        {
            return ServiceResult<RecurringLessonsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                "Укажите дни недели от 0 (воскресенье) до 6 (суббота).");
        }

        var days = dayNumbers.Distinct().Select(x => (DayOfWeek)x).ToList();
        DateOnly? origin = null;
        if (request.AcademicWeekStart is DateOnly given && given != default)
        {
            await _settings.UpsertAsync(ownerId, given, cancellationToken);
            origin = given;
        }
        else if (RecurrenceKinds.UsesAcademicWeek(repeat))
        {
            origin = await _settings.GetOriginAsync(ownerId, cancellationToken);
        }

        if (RecurrenceKinds.UsesAcademicWeek(repeat) && origin is null)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                "Укажите исходную дату учебной недели.");
        }

        var bellResult = await _bells.FindAsync(ownerId, request.BellScheduleId, request.PairNumber, cancellationToken);
        if (!bellResult.IsSuccess)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(bellResult.StatusCode, bellResult.Title ?? ScheduleRules.ValidationTitle, bellResult.Detail ?? "Пара не найдена в расписании звонков.");
        }

        TimeOnly startTime;
        TimeOnly endTime;
        var bell = bellResult.Value;
        if (request.BellScheduleId is not null || request.PairNumber is not null)
        {
            if (bell is null)
            {
                return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Пара не найдена в расписании звонков.");
            }

            startTime = bell.StartsAt;
            endTime = bell.EndsAt;
        }
        else
        {
            if (request.EndTime <= request.StartTime)
            {
                return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Время конца должно быть позже начала.");
            }

            startTime = request.StartTime;
            endTime = request.EndTime;
        }

        var dates = WeekCalendar.Enumerate(repeat, days, request.ValidFrom, request.ValidTo, origin);
        if (dates.Count == 0)
        {
            var empty = repeat switch
            {
                RecurrenceKinds.Biweekly => "В выбранном периоде нет занятий с шагом через неделю.",
                RecurrenceKinds.Numerator => "В выбранном периоде нет недель числителя для этих дней.",
                RecurrenceKinds.Denominator => "В выбранном периоде нет недель знаменателя для этих дней.",
                _ => "В выбранном периоде нет выбранных дней недели."
            };
            return ServiceResult<RecurringLessonsDto>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, empty);
        }

        if (dates.Count > ScheduleRules.MaxRecurringOccurrences)
        {
            return ServiceResult<RecurringLessonsDto>.Fail(
                StatusCodes.Status400BadRequest,
                ScheduleRules.ValidationTitle,
                $"За один раз можно создать не больше {ScheduleRules.MaxRecurringOccurrences} занятий.");
        }

        var offset = TimeSpan.FromMinutes(request.UtcOffsetMinutes);
        var series = new LessonSeries
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerId,
            Repeat = repeat,
            DaysOfWeek = string.Join(',', dayNumbers.Distinct().OrderBy(x => x)),
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            AcademicWeekStart = origin,
            BellSchedule = bell,
            BellScheduleId = bell is null || bell.Id == 0 ? null : bell.Id,
            StartTime = startTime,
            EndTime = endTime,
            UtcOffsetMinutes = request.UtcOffsetMinutes,
            CreatedAt = DateTimeOffset.UtcNow
        };
        _db.LessonSeries.Add(series);

        var pending = new List<Lesson>();
        var conflicts = new List<Lesson>();
        foreach (var date in dates)
        {
            var prepared = await PrepareNewAsync(ownerId, new CreateLessonRequest
            {
                SubjectId = request.SubjectId,
                SubjectName = request.SubjectName,
                LessonTypeId = request.LessonTypeId,
                LessonTypeCode = request.LessonTypeCode,
                ClassroomId = request.ClassroomId,
                Room = request.Room,
                Building = request.Building,
                GroupIds = request.GroupIds,
                GroupNames = request.GroupNames,
                BellScheduleId = request.BellScheduleId ?? (bell is null || bell.Id == 0 ? null : bell.Id),
                PairNumber = request.PairNumber,
                LessonDate = date,
                StartsAt = new DateTimeOffset(date.ToDateTime(startTime), offset),
                EndsAt = new DateTimeOffset(date.ToDateTime(endTime), offset),
                UtcOffsetMinutes = request.UtcOffsetMinutes,
                Topic = request.Topic,
                Notes = request.Notes
            }, cancellationToken);
            if (!prepared.IsSuccess || prepared.Value is null)
            {
                return ServiceResult<RecurringLessonsDto>.Fail(
                    prepared.StatusCode,
                    prepared.Title ?? ScheduleRules.ValidationTitle,
                    prepared.Detail ?? "Не удалось создать занятие серии.");
            }

            var created = prepared.Value;
            created.Series = series;
            created.SeriesId = series.Id;
            var found = await FindConflictsAsync(ownerId, created.StartsAt!.Value, created.EndsAt!.Value, created.Id, pending, cancellationToken);
            if (found.Count > 0)
            {
                conflicts.AddRange(found);
            }

            pending.Add(created);
        }

        var distinct = LessonMapper.Distinct(conflicts);
        if (distinct.Count > 0 && !request.ConfirmConflicts)
        {
            return ConflictResult<RecurringLessonsDto>(distinct);
        }

        foreach (var created in pending)
        {
            _history.Stage(created, created.Id, ownerId, ChangeTypes.Created, "Занятие создано в серии.", null, LessonMapper.ToJson(created));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<RecurringLessonsDto>.Created(new RecurringLessonsDto
        {
            SeriesId = series.Id,
            Repeat = series.Repeat,
            CreatedCount = pending.Count,
            Lessons = pending.Select(LessonMapper.ToDto).ToList()
        });
    }

    private ServiceResult<LessonUpdatePlan> PlanUpdate(
        Lesson target,
        UpdateLessonRequest request,
        BellSchedule? requestedBell,
        Subject? sharedSubject,
        LessonType? sharedType,
        Classroom? sharedClassroom,
        IReadOnlyList<StudentGroup>? sharedGroups)
    {
        var date = request.ApplyToSeries ? target.LessonDate : request.LessonDate ?? target.LessonDate;
        DateTimeOffset? start;
        DateTimeOffset? end;
        BellSchedule? bell;

        if (requestedBell is not null)
        {
            var offset = request.UtcOffsetMinutes is int minutes
                ? TimeSpan.FromMinutes(minutes)
                : target.StartsAt?.Offset ?? TimeSpan.Zero;
            start = At(date, requestedBell.StartsAt, offset);
            end = At(date, requestedBell.EndsAt, offset);
            bell = requestedBell;
        }
        else if (request.StartsAt is not null && request.EndsAt is not null)
        {
            if (request.ApplyToSeries)
            {
                start = At(date, TimeOnly.FromTimeSpan(request.StartsAt.Value.TimeOfDay), request.StartsAt.Value.Offset);
                end = At(date, TimeOnly.FromTimeSpan(request.EndsAt.Value.TimeOfDay), request.EndsAt.Value.Offset);
            }
            else
            {
                start = request.StartsAt;
                end = request.EndsAt;
            }

            bell = null;
        }
        else if (!request.ApplyToSeries
                 && request.LessonDate is not null
                 && request.LessonDate != target.LessonDate
                 && target.StartsAt is not null
                 && target.EndsAt is not null)
        {
            var offset = target.StartsAt.Value.Offset;
            if (target.BellSchedule is not null)
            {
                start = At(date, target.BellSchedule.StartsAt, offset);
                end = At(date, target.BellSchedule.EndsAt, offset);
                bell = target.BellSchedule;
            }
            else
            {
                start = At(date, TimeOnly.FromTimeSpan(target.StartsAt.Value.TimeOfDay), offset);
                end = At(date, TimeOnly.FromTimeSpan(target.EndsAt.Value.TimeOfDay), target.EndsAt.Value.Offset);
                bell = null;
            }
        }
        else
        {
            start = target.StartsAt;
            end = target.EndsAt;
            bell = target.BellSchedule;
        }

        if (start is null || end is null)
        {
            return ServiceResult<LessonUpdatePlan>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, "Укажите время занятия или звонок.");
        }

        var slotError = SlotError(start.Value, end.Value);
        if (slotError is not null)
        {
            return ServiceResult<LessonUpdatePlan>.Fail(StatusCodes.Status400BadRequest, ScheduleRules.ValidationTitle, slotError);
        }

        var groups = sharedGroups ?? target.LessonGroups.Select(x => x.StudentGroup).ToList();
        return ServiceResult<LessonUpdatePlan>.Ok(new LessonUpdatePlan
        {
            Lesson = target,
            Subject = sharedSubject ?? target.Subject,
            Type = sharedType ?? target.LessonType,
            Classroom = sharedClassroom ?? target.Classroom,
            Groups = groups,
            Date = date,
            Start = start.Value,
            End = end.Value,
            Bell = bell,
            Topic = request.ClearTopic ? null : request.Topic is null ? target.Topic : CleanOptional(request.Topic),
            Notes = request.ClearNotes ? null : request.Notes is null ? target.Notes : CleanOptional(request.Notes),
            Moved = target.LessonDate != date || target.StartsAt != start || target.EndsAt != end
        });
    }

    private static void ApplyUpdate(LessonUpdatePlan plan)
    {
        var lesson = plan.Lesson;
        lesson.Subject = plan.Subject;
        lesson.SubjectId = plan.Subject.Id;
        lesson.LessonType = plan.Type;
        lesson.LessonTypeId = plan.Type.Id;
        lesson.Classroom = plan.Classroom;
        lesson.ClassroomId = plan.Classroom.Id;
        lesson.LessonDate = plan.Date;
        lesson.StartsAt = plan.Start;
        lesson.EndsAt = plan.End;
        lesson.BellSchedule = plan.Bell;
        lesson.BellScheduleId = plan.Bell is null || plan.Bell.Id == 0 ? null : plan.Bell.Id;
        lesson.Topic = plan.Topic;
        lesson.Notes = plan.Notes;
        lesson.UpdatedAt = DateTimeOffset.UtcNow;
        ReplaceGroups(lesson, plan.Groups);
    }

    private static DateTimeOffset At(DateOnly date, TimeOnly time, TimeSpan offset) =>
        new(date.ToDateTime(time), offset);

    private sealed class LessonUpdatePlan
    {
        public required Lesson Lesson { get; init; }
        public required Subject Subject { get; init; }
        public required LessonType Type { get; init; }
        public required Classroom Classroom { get; init; }
        public required IReadOnlyList<StudentGroup> Groups { get; init; }
        public required DateOnly Date { get; init; }
        public required DateTimeOffset Start { get; init; }
        public required DateTimeOffset End { get; init; }
        public BellSchedule? Bell { get; init; }
        public string? Topic { get; init; }
        public string? Notes { get; init; }
        public required bool Moved { get; init; }
    }
}
