using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartUniversity.Schedule.Api.DTOs;

namespace SmartUniversity.Schedule.Tests;

public sealed class TwoWeekScenarioTests
{
    private static readonly DateOnly Start = new(2026, 12, 7);
    private static readonly DateOnly End = new(2026, 12, 20);

    [Fact]
    public async Task Scenario01_Today_Returns_Only_The_Current_Day()
    {
        Assert.Equal(14, End.DayNumber - Start.DayNumber + 1);
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await SeedAsync(client);

        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.Zero).DateTime);
        await CreateAsync(client, "Маркер сегодня", "18", today, 18, 0, 19, 0, ["ИС-21"]);
        var earlier = await CreateAsync(client, "Маркер прошлой недели", "18", today.AddDays(-7), 18, 0, 19, 0, ["ИС-21"]);
        var later = await CreateAsync(client, "Маркер следующей недели", "18", today.AddDays(7), 18, 0, 19, 0, ["ИС-21"]);

        var response = await client.GetAsync("/api/schedule/today?offsetMinutes=0");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<List<LessonDto>>(Json());
        Assert.NotNull(list);
        Assert.NotEmpty(list);
        Assert.All(list, lesson => Assert.Equal(today, lesson.LessonDate));
        Assert.Contains(list, lesson => lesson.SubjectName == "Маркер сегодня");
        Assert.DoesNotContain(list, lesson => lesson.Id == earlier.Id || lesson.Id == later.Id);

        var span = await PeriodAsync(client, today.AddDays(-7), today.AddDays(7));
        Assert.True(span.Max(lesson => lesson.LessonDate).DayNumber - span.Min(lesson => lesson.LessonDate).DayNumber >= 13);
    }

    [Fact]
    public async Task Scenario02_Week_Returns_Seven_Days_And_Not_The_Other_Week()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);

        var first = await WeekAsync(client, new DateOnly(2026, 12, 9));
        var second = await WeekAsync(client, new DateOnly(2026, 12, 16));

        Assert.Equal(
            new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 11) },
            first.Select(lesson => lesson.LessonDate).Order().ToArray());
        Assert.Equal(
            new[] { new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16), new DateOnly(2026, 12, 18), new DateOnly(2026, 12, 20) },
            second.Select(lesson => lesson.LessonDate).Order().ToArray());
        Assert.DoesNotContain(second, lesson => lesson.Id == seeded[0].Id);
        Assert.Equal(7, (await PeriodAsync(client, Start, End)).Count);
    }

    [Fact]
    public async Task Scenario03_Add_Lesson_Appears_In_The_Two_Week_Period()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await SeedAsync(client);

        var created = await CreateAsync(client, "Логика", "7", new DateOnly(2026, 12, 10), 8, 0, 9, 30, ["ПИ-31"]);
        var byId = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{created.Id}", Json());
        Assert.NotNull(byId);
        Assert.Equal("Логика", byId.SubjectName);
        Assert.Equal(new DateOnly(2026, 12, 10), byId.LessonDate);

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(8, period.Count);
        Assert.Contains(period, lesson => lesson.Id == created.Id);
    }

    [Fact]
    public async Task Scenario04_Edit_Changes_The_Lesson_And_Keeps_The_Rest()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);
        var target = seeded[0];

        var edit = await client.PutAsJsonAsync($"/api/lessons/{target.Id}", new UpdateLessonRequest
        {
            Topic = "Деревья",
            Notes = "Глава 2"
        });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var updated = await edit.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(updated);
        Assert.Equal("Деревья", updated.Topic);
        Assert.Equal("Глава 2", updated.Notes);
        Assert.Equal(target.LessonDate, updated.LessonDate);
        Assert.Equal(2, updated.Groups.Count);

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(7, period.Count);
        Assert.Equal("Деревья", period.Single(lesson => lesson.Id == target.Id).Topic);
    }

    [Fact]
    public async Task Scenario05_Delete_Removes_The_Lesson_And_Keeps_History()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);
        var target = seeded[^1];

        var deleted = await client.DeleteAsync($"/api/lessons/{target.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/lessons/{target.Id}")).StatusCode);

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(6, period.Count);
        Assert.DoesNotContain(period, lesson => lesson.Id == target.Id);
        Assert.Equal(Start, period.Min(lesson => lesson.LessonDate));
        Assert.Equal(new DateOnly(2026, 12, 18), period.Max(lesson => lesson.LessonDate));

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{target.Id}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, row => row.ChangeType == "Deleted");
    }

    [Fact]
    public async Task Scenario06_Reschedule_Moves_The_Lesson_Inside_The_Two_Weeks()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);
        var target = seeded.Single(lesson => lesson.LessonDate == new DateOnly(2026, 12, 11));

        var move = await client.PutAsJsonAsync($"/api/lessons/{target.Id}", new UpdateLessonRequest
        {
            LessonDate = new DateOnly(2026, 12, 15),
            StartsAt = At(new DateOnly(2026, 12, 15), 16, 0),
            EndsAt = At(new DateOnly(2026, 12, 15), 17, 30)
        });
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);

        var friday = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/day?date=2026-12-11", Json());
        var tuesday = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/day?date=2026-12-15", Json());
        Assert.NotNull(friday);
        Assert.NotNull(tuesday);
        Assert.DoesNotContain(friday, lesson => lesson.Id == target.Id);
        Assert.Contains(tuesday, lesson => lesson.Id == target.Id && lesson.LessonDate == new DateOnly(2026, 12, 15));

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{target.Id}/history", Json());
        var row = Assert.Single(history!, row => row.ChangeType == "Rescheduled");
        Assert.Equal("2026-12-11", row.PreviousValues!.Value.GetProperty("lessonDate").GetString());
        Assert.Equal("2026-12-15", row.NewValues!.Value.GetProperty("lessonDate").GetString());
    }

    [Fact]
    public async Task Scenario07_Cancel_Releases_The_Slot_And_Writes_History()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);
        var target = seeded.Single(lesson => lesson.LessonDate == new DateOnly(2026, 12, 9));

        var cancel = await client.PostAsync($"/api/lessons/{target.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var cancelled = await cancel.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.Equal("Cancelled", cancelled!.Status);

        var replacement = await CreateAsync(client, "Базы данных", "204", new DateOnly(2026, 12, 9), 11, 0, 12, 30, ["ИС-21"]);
        Assert.NotEqual(target.Id, replacement.Id);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{target.Id}/history", Json());
        Assert.Contains(history!, row => row.ChangeType == "Cancelled");
        var period = await PeriodAsync(client, Start, End);
        Assert.Contains(period, lesson => lesson.Id == target.Id && lesson.Status == "Cancelled");
        Assert.Contains(period, lesson => lesson.Id == replacement.Id && lesson.Status == "Scheduled");
    }

    [Fact]
    public async Task Scenario08_Series_Covers_Both_Weeks_And_Updates_Together()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await SeedAsync(client);

        var response = await client.PostAsJsonAsync("/api/lessons/recurring", new RecurringLessonRequest
        {
            SubjectName = "Алгоритмы",
            LessonTypeCode = "Practice",
            Room = "15",
            GroupNames = ["ИС-21"],
            Repeat = "Weekly",
            DayOfWeek = (int)DayOfWeek.Monday,
            StartTime = new TimeOnly(15, 0),
            EndTime = new TimeOnly(16, 30),
            ValidFrom = Start,
            ValidTo = End,
            UtcOffsetMinutes = 0
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<RecurringLessonsDto>(Json());
        Assert.NotNull(created);
        Assert.Equal(2, created.CreatedCount);
        Assert.Equal(
            new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 14) },
            created.Lessons.Select(lesson => lesson.LessonDate).Order().ToArray());
        Assert.All(created.Lessons, lesson => Assert.Equal(created.SeriesId, lesson.SeriesId));

        var first = created.Lessons.OrderBy(lesson => lesson.LessonDate).First();
        var second = created.Lessons.OrderBy(lesson => lesson.LessonDate).Last();
        var edit = await client.PutAsJsonAsync($"/api/lessons/{first.Id}", new UpdateLessonRequest
        {
            ApplyToSeries = true,
            Topic = "Обе недели"
        });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var left = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{first.Id}", Json());
        var right = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{second.Id}", Json());
        Assert.Equal("Обе недели", left!.Topic);
        Assert.Equal("Обе недели", right!.Topic);
        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(9, period.Count);
    }

    [Fact]
    public async Task Scenario09_Lesson_Keeps_Several_Groups()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);

        var mondays = seeded.Where(lesson => lesson.SubjectName == "Информатика").ToList();
        Assert.Equal(2, mondays.Count);
        Assert.All(mondays, lesson =>
        {
            Assert.Equal(2, lesson.Groups.Count);
            Assert.Contains(lesson.Groups, group => group.GroupName == "ИС-21");
            Assert.Contains(lesson.Groups, group => group.GroupName == "ИС-22");
        });

        var byGroup = await PeriodAsync(client, Start, End, "group=ИС-22");
        Assert.Equal(2, byGroup.Count);
        Assert.All(byGroup, lesson => Assert.Equal("Информатика", lesson.SubjectName));
    }

    [Fact]
    public async Task Scenario10_Overlap_Does_Not_Save_Without_Confirmation()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await SeedAsync(client);

        var overlap = await client.PostAsJsonAsync("/api/lessons", Lesson("Информатика", "101", new DateOnly(2026, 12, 7), 9, 30, 10, 0, ["ИС-21"]));
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        var day = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/day?date=2026-12-07", Json());
        Assert.NotNull(day);
        Assert.Single(day);
        Assert.Equal(7, (await PeriodAsync(client, Start, End)).Count);
    }

    [Fact]
    public async Task Scenario11_Import_Json_Adds_Lessons_In_Both_Weeks()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var response = await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("import-two-weeks", "Импорт", "Практика"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var imported = await response.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.NotNull(imported);
        Assert.Equal(2, imported.Created);
        Assert.Equal(0, imported.Errors);

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(2, period.Count);
        Assert.Contains(period, lesson => lesson.ExternalId == "ext-week-1" && lesson.LessonDate == new DateOnly(2026, 12, 8));
        Assert.Contains(period, lesson => lesson.ExternalId == "ext-week-2" && lesson.LessonDate == new DateOnly(2026, 12, 15));
        Assert.Equal(7, period.Max(lesson => lesson.LessonDate).DayNumber - period.Min(lesson => lesson.LessonDate).DayNumber);
    }

    [Fact]
    public async Task Scenario12_Repeating_The_Same_Import_Does_Not_Duplicate()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var request = ImportRequest("import-replay", "Первый", "Первый");

        var firstResponse = await client.PostAsJsonAsync("/api/schedule/import", request);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<ImportResultDto>(Json());

        var secondResponse = await client.PostAsJsonAsync("/api/schedule/import", request);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var second = await secondResponse.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.Equal(first!.BatchId, second!.BatchId);
        Assert.Equal(first.LessonIds, second.LessonIds);
        Assert.Equal(2, (await PeriodAsync(client, Start, End)).Count);
    }

    [Fact]
    public async Task Scenario13_Second_Import_Updates_By_ExternalId()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("import-create", "Старая", "Старая"));

        var response = await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("import-update", "Новая тема", "Новая тема"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.NotNull(updated);
        Assert.Equal(0, updated.Created);
        Assert.Equal(2, updated.Updated);
        Assert.All(updated.Items, item => Assert.Equal("Updated", item.Outcome));

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(2, period.Count);
        Assert.All(period, lesson => Assert.Equal("Новая тема", lesson.Topic));
    }

    [Fact]
    public async Task Scenario14_Filter_By_Subject_And_Group()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await SeedAsync(client);

        var informatics = await PeriodAsync(client, Start, End, "subject=Информатика&group=ИС-22");
        Assert.Equal(2, informatics.Count);
        Assert.All(informatics, lesson =>
        {
            Assert.Equal("Информатика", lesson.SubjectName);
            Assert.Contains(lesson.Groups, group => group.GroupName == "ИС-22");
        });

        var databases = await PeriodAsync(client, Start, End, "subject=Базы данных&group=ИС-21");
        Assert.Equal(
            new[] { new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 16) },
            databases.Select(lesson => lesson.LessonDate).Order().ToArray());

        var none = await PeriodAsync(client, Start, End, "subject=Информатика&group=ПИ-31");
        Assert.Empty(none);
    }

    [Fact]
    public async Task Scenario15_Next_Lesson_Is_The_Nearest_Scheduled_One()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);

        var first = await client.GetFromJsonAsync<LessonDto>("/api/schedule/next?from=2026-12-07T00:00:00Z", Json());
        Assert.NotNull(first);
        Assert.Equal(seeded[0].Id, first.Id);
        Assert.Equal(new DateOnly(2026, 12, 7), first.LessonDate);

        var afterMonday = await client.GetFromJsonAsync<LessonDto>("/api/schedule/next?from=2026-12-07T10:30:00Z", Json());
        Assert.Equal(new DateOnly(2026, 12, 9), afterMonday!.LessonDate);

        var math = await client.GetFromJsonAsync<LessonDto>("/api/schedule/next?from=2026-12-07T00:00:00Z&subject=Математика&group=ПИ-31", Json());
        Assert.Equal(new DateOnly(2026, 12, 11), math!.LessonDate);

        var none = await client.GetAsync("/api/schedule/next?from=2026-12-20T17:00:00Z");
        Assert.Equal(HttpStatusCode.NoContent, none.StatusCode);
    }

    [Fact]
    public async Task Scenario16_History_Stores_Previous_And_New_Values()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var seeded = await SeedAsync(client);
        var target = seeded.Single(lesson => lesson.LessonDate == new DateOnly(2026, 12, 18));

        var edit = await client.PutAsJsonAsync($"/api/lessons/{target.Id}", new UpdateLessonRequest { Topic = "Производные" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{target.Id}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, row => row.ChangeType == "Created");
        var updated = Assert.Single(history, row => row.ChangeType == "Updated");
        Assert.Equal(JsonValueKind.Null, updated.PreviousValues!.Value.GetProperty("topic").ValueKind);
        Assert.Equal("Производные", updated.NewValues!.Value.GetProperty("topic").GetString());
    }

    [Fact]
    public async Task Scenario18_Other_Teachers_Lesson_Is_NotFound()
    {
        using var factory = new ScheduleApiFactory();
        using var owner = Client(factory, "teacher-a");
        using var other = Client(factory, "teacher-b");
        var seeded = await SeedAsync(owner);

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/lessons/{seeded[0].Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/lessons/{seeded[0].Id}/history")).StatusCode);

        var week = await WeekAsync(other, new DateOnly(2026, 12, 9));
        var period = await PeriodAsync(other, Start, End);
        Assert.Empty(week);
        Assert.Empty(period);
        Assert.Equal(7, (await PeriodAsync(owner, Start, End)).Count);
    }

    [Fact]
    public async Task Scenario19_Requests_Without_A_Token_Are_Unauthorized()
    {
        using var factory = new ScheduleApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schedule/today")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schedule/week?date=2026-12-07")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schedule/next")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schedule/day?date=2026-12-07")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/schedule/period?from=2026-12-07&to=2026-12-20")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/lessons/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("no-token", "Тема", "Тема"))).StatusCode);
    }

    [Fact]
    public async Task Scenario21_Repeat_Import_Does_Not_Overwrite_A_Manual_Edit()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var first = await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("manual-create", "Из файла", "Из файла"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var imported = await first.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        var lessonId = imported!.Items.Single(item => item.ExternalId == "ext-week-1").LessonId!.Value;

        var edit = await client.PutAsJsonAsync($"/api/lessons/{lessonId}", new UpdateLessonRequest { Topic = "Своя тема" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var again = await client.PostAsJsonAsync("/api/schedule/import", ImportRequest("manual-replay", "Чужая тема", "Чужая тема"));
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        var result = await again.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.NotNull(result);
        Assert.Equal("Skipped", result.Items.Single(item => item.ExternalId == "ext-week-1").Outcome);
        Assert.Equal("Updated", result.Items.Single(item => item.ExternalId == "ext-week-2").Outcome);

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(2, period.Count);
        Assert.Equal("Своя тема", period.Single(lesson => lesson.Id == lessonId).Topic);
        Assert.Equal("Чужая тема", period.Single(lesson => lesson.ExternalId == "ext-week-2").Topic);
    }

    private static async Task<List<LessonDto>> SeedAsync(HttpClient client)
    {
        var lessons = new List<LessonDto>
        {
            await CreateAsync(client, "Информатика", "101", new DateOnly(2026, 12, 7), 9, 0, 10, 30, ["ИС-21", "ИС-22"]),
            await CreateAsync(client, "Базы данных", "204", new DateOnly(2026, 12, 9), 11, 0, 12, 30, ["ИС-21"]),
            await CreateAsync(client, "Математика", "12", new DateOnly(2026, 12, 11), 14, 0, 15, 30, ["ПИ-31"]),
            await CreateAsync(client, "Информатика", "101", new DateOnly(2026, 12, 14), 9, 0, 10, 30, ["ИС-21", "ИС-22"]),
            await CreateAsync(client, "Базы данных", "204", new DateOnly(2026, 12, 16), 11, 0, 12, 30, ["ИС-21"]),
            await CreateAsync(client, "Математика", "12", new DateOnly(2026, 12, 18), 14, 0, 15, 30, ["ПИ-31"]),
            await CreateAsync(client, "Консультация", "1", new DateOnly(2026, 12, 20), 16, 0, 17, 0, ["ИС-21"])
        };

        var period = await PeriodAsync(client, Start, End);
        Assert.Equal(7, period.Count);
        Assert.Equal(Start, period.Min(lesson => lesson.LessonDate));
        Assert.Equal(End, period.Max(lesson => lesson.LessonDate));
        return lessons;
    }

    private static async Task<LessonDto> CreateAsync(
        HttpClient client,
        string subject,
        string room,
        DateOnly date,
        int startHour,
        int startMinute,
        int endHour,
        int endMinute,
        IReadOnlyList<string> groups)
    {
        var response = await client.PostAsJsonAsync("/api/lessons", Lesson(subject, room, date, startHour, startMinute, endHour, endMinute, groups));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var lesson = await response.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(lesson);
        return lesson;
    }

    private static CreateLessonRequest Lesson(
        string subject,
        string room,
        DateOnly date,
        int startHour,
        int startMinute,
        int endHour,
        int endMinute,
        IReadOnlyList<string> groups) => new()
    {
        SubjectName = subject,
        LessonTypeCode = "Lecture",
        Room = room,
        GroupNames = groups.ToList(),
        LessonDate = date,
        StartsAt = At(date, startHour, startMinute),
        EndsAt = At(date, endHour, endMinute)
    };

    private static ImportScheduleRequest ImportRequest(string key, string firstTopic, string secondTopic) => new()
    {
        Source = "two-weeks.json",
        SourceType = "File",
        IdempotencyKey = key,
        Lessons =
        [
            new CreateLessonRequest
            {
                SubjectName = "Сети",
                LessonTypeCode = "Laboratory",
                Room = "303",
                GroupNames = ["ИС-21", "ИС-22"],
                LessonDate = new DateOnly(2026, 12, 8),
                StartsAt = At(new DateOnly(2026, 12, 8), 9, 0),
                EndsAt = At(new DateOnly(2026, 12, 8), 10, 30),
                Topic = firstTopic,
                ExternalId = "ext-week-1"
            },
            new CreateLessonRequest
            {
                SubjectName = "Сети",
                LessonTypeCode = "Laboratory",
                Room = "303",
                GroupNames = ["ИС-21"],
                LessonDate = new DateOnly(2026, 12, 15),
                StartsAt = At(new DateOnly(2026, 12, 15), 9, 0),
                EndsAt = At(new DateOnly(2026, 12, 15), 10, 30),
                Topic = secondTopic,
                ExternalId = "ext-week-2"
            }
        ]
    };

    private static async Task<List<LessonDto>> WeekAsync(HttpClient client, DateOnly date)
    {
        var lessons = await client.GetFromJsonAsync<List<LessonDto>>($"/api/schedule/week?date={date:yyyy-MM-dd}", Json());
        Assert.NotNull(lessons);
        return lessons;
    }

    private static Task<List<LessonDto>> PeriodAsync(HttpClient client, DateOnly from, DateOnly to, string? filter = null)
    {
        var query = $"/api/schedule/period?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
        if (!string.IsNullOrWhiteSpace(filter))
        {
            query += "&" + filter;
        }

        return ReadPeriodAsync(client, query);
    }

    private static async Task<List<LessonDto>> ReadPeriodAsync(HttpClient client, string url)
    {
        var lessons = await client.GetFromJsonAsync<List<LessonDto>>(url, Json());
        Assert.NotNull(lessons);
        return lessons;
    }

    private static DateTimeOffset At(DateOnly date, int hour, int minute) =>
        new(date.Year, date.Month, date.Day, hour, minute, 0, TimeSpan.Zero);

    private static HttpClient Client(ScheduleApiFactory factory, string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(userId));
        return client;
    }

    private static JsonSerializerOptions Json() => new(JsonSerializerDefaults.Web);
}
