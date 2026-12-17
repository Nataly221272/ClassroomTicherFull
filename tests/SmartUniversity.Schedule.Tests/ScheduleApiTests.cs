using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using SmartUniversity.Schedule.Api.DTOs;

namespace SmartUniversity.Schedule.Tests;

public sealed class ScheduleApiTests
{
    [Fact]
    public async Task Today_Without_Token_Returns_Unauthorized()
    {
        using var factory = new ScheduleApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/schedule/today");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_And_Read_Own_Lesson()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var created = await CreateLessonAsync(client, "Математика", "301", new DateOnly(2026, 12, 16), 10, 0, 11, 30);

        var byId = await client.GetAsync($"/api/lessons/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, byId.StatusCode);
        var lesson = await byId.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(lesson);
        Assert.Equal("teacher-a", lesson.OwnerUserId);
        Assert.Equal("Математика", lesson.SubjectName);
        Assert.Equal("Lecture", lesson.LessonTypeCode);
        Assert.Equal("301", lesson.Room);
        Assert.Equal("ИС-21", lesson.Groups[0].GroupName);

        var day = await client.GetAsync("/api/schedule/day?date=2026-12-16&subject=Математика&group=ИС-21&lessonType=Lecture&classroom=301&status=Scheduled");
        Assert.Equal(HttpStatusCode.OK, day.StatusCode);
        var list = await day.Content.ReadFromJsonAsync<List<LessonDto>>(Json());
        Assert.NotNull(list);
        Assert.Contains(list, x => x.Id == created.Id);

        var subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/subjects", Json());
        Assert.NotNull(subjects);
        Assert.Single(subjects);

        var types = await client.GetFromJsonAsync<List<LessonTypeDto>>("/api/lesson-types", Json());
        Assert.NotNull(types);
        Assert.Equal(6, types.Count);
    }

    [Fact]
    public async Task Other_User_Lesson_Returns_NotFound()
    {
        using var factory = new ScheduleApiFactory();
        using var owner = Client(factory, "teacher-a");
        using var other = Client(factory, "teacher-b");
        var created = await CreateLessonAsync(owner, "Физика", "12", new DateOnly(2026, 12, 17), 9, 0, 10, 0);

        var response = await other.GetAsync($"/api/lessons/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var history = await other.GetAsync($"/api/lessons/{created.Id}/history");
        Assert.Equal(HttpStatusCode.NotFound, history.StatusCode);

        var subjects = await other.GetFromJsonAsync<List<SubjectDto>>("/api/subjects", Json());
        Assert.NotNull(subjects);
        Assert.Empty(subjects);
    }

    [Fact]
    public async Task Overlapping_Lesson_Returns_Conflict()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await CreateLessonAsync(client, "Химия", "5", new DateOnly(2026, 12, 18), 10, 0, 11, 0);

        var overlap = await PostLessonAsync(client, Lesson("Химия", "5", new DateOnly(2026, 12, 18), 10, 30, 11, 30));
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);

        var check = await client.PostAsJsonAsync("/api/schedule/check-conflicts", new ConflictCheckRequest
        {
            StartsAt = new DateTimeOffset(2026, 12, 18, 10, 30, 0, TimeSpan.Zero),
            EndsAt = new DateTimeOffset(2026, 12, 18, 11, 30, 0, TimeSpan.Zero)
        });
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        var body = await check.Content.ReadFromJsonAsync<ConflictCheckDto>(Json());
        Assert.NotNull(body);
        Assert.True(body.HasConflict);
        Assert.NotEmpty(body.Lessons);

        var touching = await PostLessonAsync(client, Lesson("Химия", "5", new DateOnly(2026, 12, 18), 11, 0, 12, 0));
        Assert.Equal(HttpStatusCode.Created, touching.StatusCode);
    }

    [Fact]
    public async Task Cancel_Writes_History_And_Releases_Time()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var created = await CreateLessonAsync(client, "История", "8", new DateOnly(2026, 12, 19), 12, 0, 13, 0);

        var cancel = await client.PostAsync($"/api/lessons/{created.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);
        var cancelled = await cancel.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Id}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, x => x.ChangeType == "Cancelled");

        var replacement = await PostLessonAsync(client, Lesson("История", "8", new DateOnly(2026, 12, 19), 12, 0, 13, 0));
        Assert.Equal(HttpStatusCode.Created, replacement.StatusCode);
    }

    [Fact]
    public async Task Recurring_Creates_Weekly_Lessons()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var monday = new DateOnly(2026, 12, 7);
        Assert.Equal(DayOfWeek.Monday, monday.DayOfWeek);

        var response = await client.PostAsJsonAsync("/api/lessons/recurring", new RecurringLessonRequest
        {
            SubjectName = "Алгебра",
            LessonTypeCode = "Practice",
            Room = "210",
            GroupNames = ["ПИ-31"],
            DayOfWeek = (int)DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(10, 30),
            ValidFrom = monday,
            ValidTo = monday.AddDays(7),
            UtcOffsetMinutes = 0
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<RecurringLessonsDto>(Json());
        Assert.NotNull(created);
        Assert.Equal(2, created.CreatedCount);

        var period = await client.GetFromJsonAsync<List<LessonDto>>(
            "/api/schedule/period?from=2026-12-07&to=2026-12-14",
            Json());
        Assert.NotNull(period);
        Assert.Equal(2, period.Count);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Lessons[0].Id}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, x => x.ChangeType == "Created");
    }

    [Fact]
    public async Task Import_Creates_Batch_And_Lessons()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var response = await client.PostAsJsonAsync("/api/schedule/import", new ImportScheduleRequest
        {
            Source = "schedule.csv",
            SourceType = "File",
            Lessons =
            [
                Lesson("Информатика", "101", new DateOnly(2026, 12, 21), 8, 0, 9, 30),
                Lesson("Информатика", "101", new DateOnly(2026, 12, 22), 8, 0, 9, 30)
            ]
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var imported = await response.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.NotNull(imported);
        Assert.Equal(2, imported.ItemsImported);
        Assert.Equal(2, imported.LessonIds.Count);

        var batches = await client.GetFromJsonAsync<List<ImportBatchDto>>("/api/schedule/import/history", Json());
        Assert.NotNull(batches);
        Assert.Single(batches);
        Assert.Equal("schedule.csv", batches[0].Source);

        var lesson = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{imported.LessonIds[0]}", Json());
        Assert.NotNull(lesson);
        Assert.Equal("Информатика", lesson.SubjectName);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{imported.LessonIds[0]}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, x => x.ChangeType == "Imported");
    }

    [Fact]
    public async Task Reschedule_And_Complete_Update_Status_And_History()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var created = await CreateLessonAsync(client, "Философия", "2", new DateOnly(2026, 12, 23), 14, 0, 15, 0);

        var move = await client.PutAsJsonAsync($"/api/lessons/{created.Id}", new UpdateLessonRequest
        {
            LessonDate = new DateOnly(2026, 12, 24),
            StartsAt = new DateTimeOffset(2026, 12, 24, 16, 0, 0, TimeSpan.Zero),
            EndsAt = new DateTimeOffset(2026, 12, 24, 17, 0, 0, TimeSpan.Zero)
        });
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        var moved = await move.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(moved);
        Assert.Equal(new DateOnly(2026, 12, 24), moved.LessonDate);

        var complete = await client.PostAsync($"/api/lessons/{created.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        var completed = await complete.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(completed);
        Assert.Equal("Completed", completed.Status);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Id}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, x => x.ChangeType == "Rescheduled");
        Assert.Contains(history, x => x.ChangeType == "Completed");

        var blocked = await PostLessonAsync(client, Lesson("Философия", "2", new DateOnly(2026, 12, 24), 16, 0, 17, 0));
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
    }

    [Fact]
    public async Task Recurring_On_Selected_Days_Updates_One_Or_Whole_Series()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var monday = new DateOnly(2026, 12, 7);
        Assert.Equal(DayOfWeek.Monday, monday.DayOfWeek);

        var created = await RecurAsync(client, new RecurringLessonRequest
        {
            SubjectName = "Геометрия",
            LessonTypeCode = "Lecture",
            Room = "14",
            GroupNames = ["ИС-21"],
            Repeat = "Weekly",
            DaysOfWeek = [(int)DayOfWeek.Monday, (int)DayOfWeek.Wednesday],
            StartTime = new TimeOnly(10, 0),
            EndTime = new TimeOnly(11, 30),
            ValidFrom = monday,
            ValidTo = new DateOnly(2026, 12, 16)
        });
        Assert.Equal(4, created.CreatedCount);
        Assert.Equal(
            new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 16) },
            created.Lessons.Select(x => x.LessonDate).Order().ToArray());
        Assert.All(created.Lessons, x => Assert.Equal(created.SeriesId, x.SeriesId));

        var first = created.Lessons.OrderBy(x => x.LessonDate).First();
        var second = created.Lessons.OrderBy(x => x.LessonDate).Skip(1).First();
        var seriesEdit = await client.PutAsJsonAsync($"/api/lessons/{first.Id}", new UpdateLessonRequest
        {
            ApplyToSeries = true,
            Topic = "Общая"
        });
        Assert.Equal(HttpStatusCode.OK, seriesEdit.StatusCode);

        var period = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/period?from=2026-12-07&to=2026-12-16", Json());
        Assert.NotNull(period);
        Assert.Equal(4, period.Count);
        Assert.All(period, x => Assert.Equal("Общая", x.Topic));

        var one = await client.PutAsJsonAsync($"/api/lessons/{first.Id}", new UpdateLessonRequest { Topic = "Одна" });
        Assert.Equal(HttpStatusCode.OK, one.StatusCode);
        var alone = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{first.Id}", Json());
        var sibling = await client.GetFromJsonAsync<LessonDto>($"/api/lessons/{second.Id}", Json());
        Assert.Equal("Одна", alone!.Topic);
        Assert.Equal("Общая", sibling!.Topic);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{second.Id}/history", Json());
        Assert.NotNull(history);
        var seriesRow = Assert.Single(history, x => x.ChangeType == "SeriesUpdated");
        Assert.Equal("Общая", seriesRow.NewValues!.Value.GetProperty("topic").GetString());
    }

    [Fact]
    public async Task Recurring_Every_Other_Week_Skips_The_Week_Between()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var created = await RecurAsync(client, new RecurringLessonRequest
        {
            SubjectName = "Логика",
            LessonTypeCode = "Practice",
            Room = "4",
            GroupNames = ["ИС-21"],
            Repeat = "Biweekly",
            DayOfWeek = (int)DayOfWeek.Monday,
            StartTime = new TimeOnly(12, 0),
            EndTime = new TimeOnly(13, 0),
            ValidFrom = new DateOnly(2026, 12, 7),
            ValidTo = new DateOnly(2026, 12, 21)
        });

        Assert.Equal(
            new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 21) },
            created.Lessons.Select(x => x.LessonDate).Order().ToArray());
    }

    [Fact]
    public async Task Numerator_And_Denominator_Follow_The_Given_Week_Origin()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var origin = new DateOnly(2026, 12, 14);

        var numerator = await RecurAsync(client, WeekRequest("Numerator", origin));
        Assert.Equal(new[] { origin }, numerator.Lessons.Select(x => x.LessonDate).ToArray());

        var denominator = await RecurAsync(client, WeekRequest("Denominator", origin));
        Assert.Equal(
            new[] { new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 21) },
            denominator.Lessons.Select(x => x.LessonDate).Order().ToArray());

        var settings = await client.GetFromJsonAsync<ScheduleSettingsDto>("/api/schedule/settings", Json());
        Assert.NotNull(settings);
        Assert.Equal(origin, settings.AcademicWeekStart);
    }

    [Fact]
    public async Task Conflict_Without_Confirmation_Does_Not_Save_And_Confirmation_Does()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await CreateLessonAsync(client, "Химия", "5", new DateOnly(2026, 12, 18), 10, 0, 11, 0);

        var overlap = await PostLessonAsync(client, Lesson("Химия", "5", new DateOnly(2026, 12, 18), 10, 30, 11, 30));
        Assert.Equal(HttpStatusCode.Conflict, overlap.StatusCode);
        using (var document = await JsonDocument.ParseAsync(await overlap.Content.ReadAsStreamAsync()))
        {
            var lessons = document.RootElement.EnumerateObject()
                .First(x => x.Name.Equals("lessons", StringComparison.OrdinalIgnoreCase));
            Assert.True(lessons.Value.GetArrayLength() >= 1);
        }

        var day = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/day?date=2026-12-18", Json());
        Assert.NotNull(day);
        Assert.Single(day);

        var confirmed = Lesson("Химия", "5", new DateOnly(2026, 12, 18), 10, 30, 11, 30);
        confirmed.ConfirmConflicts = true;
        var saved = await PostLessonAsync(client, confirmed);
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);

        var after = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/day?date=2026-12-18", Json());
        Assert.NotNull(after);
        Assert.Equal(2, after.Count);
    }

    [Fact]
    public async Task History_Stores_Previous_And_New_Values()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var created = await CreateLessonAsync(client, "Этика", "3", new DateOnly(2026, 12, 23), 14, 0, 15, 0);

        var edit = await client.PutAsJsonAsync($"/api/lessons/{created.Id}", new UpdateLessonRequest { Topic = "Смысл" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var afterEdit = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Id}/history", Json());
        Assert.NotNull(afterEdit);
        var updated = Assert.Single(afterEdit, x => x.ChangeType == "Updated");
        Assert.Equal(JsonValueKind.Null, updated.PreviousValues!.Value.GetProperty("topic").ValueKind);
        Assert.Equal("Смысл", updated.NewValues!.Value.GetProperty("topic").GetString());

        var move = await client.PutAsJsonAsync($"/api/lessons/{created.Id}", new UpdateLessonRequest
        {
            LessonDate = new DateOnly(2026, 12, 24),
            StartsAt = new DateTimeOffset(2026, 12, 24, 16, 0, 0, TimeSpan.Zero),
            EndsAt = new DateTimeOffset(2026, 12, 24, 17, 0, 0, TimeSpan.Zero)
        });
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        var afterMove = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Id}/history", Json());
        var rescheduled = Assert.Single(afterMove!, x => x.ChangeType == "Rescheduled");
        Assert.Equal("2026-12-23", rescheduled.PreviousValues!.Value.GetProperty("lessonDate").GetString());
        Assert.Equal("2026-12-24", rescheduled.NewValues!.Value.GetProperty("lessonDate").GetString());

        var deleted = await client.DeleteAsync($"/api/lessons/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/lessons/{created.Id}")).StatusCode);

        var afterDelete = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{created.Id}/history", Json());
        Assert.NotNull(afterDelete);
        var removal = Assert.Single(afterDelete, x => x.ChangeType == "Deleted");
        Assert.Equal("Scheduled", removal.PreviousValues!.Value.GetProperty("status").GetString());
        Assert.Null(removal.NewValues);
    }

    [Fact]
    public async Task Lesson_Pair_Times_Come_From_Bell_Schedule()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var bell = await client.PostAsJsonAsync("/api/bell-schedule", new SaveBellScheduleRequest
        {
            PairNumber = 1,
            StartsAt = new TimeOnly(8, 15),
            EndsAt = new TimeOnly(9, 45),
            Name = "Первая"
        });
        Assert.Equal(HttpStatusCode.Created, bell.StatusCode);

        var response = await PostLessonAsync(client, new CreateLessonRequest
        {
            SubjectName = "Физика",
            LessonTypeCode = "Lecture",
            Room = "15",
            GroupNames = ["ИС-21"],
            LessonDate = new DateOnly(2026, 12, 18),
            PairNumber = 1
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var lesson = await response.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(lesson);
        Assert.Equal((short)1, lesson.PairNumber);
        Assert.Equal("Первая", lesson.PairName);
        Assert.Equal(8, lesson.StartsAt!.Value.Hour);
        Assert.Equal(15, lesson.StartsAt.Value.Minute);
        Assert.Equal(9, lesson.EndsAt!.Value.Hour);
        Assert.Equal(45, lesson.EndsAt.Value.Minute);
    }

    private static HttpClient Client(ScheduleApiFactory factory, string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(userId));
        return client;
    }

    private static async Task<LessonDto> CreateLessonAsync(
        HttpClient client,
        string subject,
        string room,
        DateOnly date,
        int startHour,
        int startMinute,
        int endHour,
        int endMinute)
    {
        var response = await PostLessonAsync(client, Lesson(subject, room, date, startHour, startMinute, endHour, endMinute));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var lesson = await response.Content.ReadFromJsonAsync<LessonDto>(Json());
        Assert.NotNull(lesson);
        return lesson;
    }

    private static Task<HttpResponseMessage> PostLessonAsync(HttpClient client, CreateLessonRequest request) =>
        client.PostAsJsonAsync("/api/lessons", request);

    private static CreateLessonRequest Lesson(
        string subject,
        string room,
        DateOnly date,
        int startHour,
        int startMinute,
        int endHour,
        int endMinute) => new()
    {
        SubjectName = subject,
        LessonTypeCode = "Lecture",
        Room = room,
        GroupNames = ["ИС-21"],
        LessonDate = date,
        StartsAt = new DateTimeOffset(date.Year, date.Month, date.Day, startHour, startMinute, 0, TimeSpan.Zero),
        EndsAt = new DateTimeOffset(date.Year, date.Month, date.Day, endHour, endMinute, 0, TimeSpan.Zero)
    };

    private static async Task<RecurringLessonsDto> RecurAsync(HttpClient client, RecurringLessonRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/lessons/recurring", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<RecurringLessonsDto>(Json());
        Assert.NotNull(created);
        return created;
    }

    private static RecurringLessonRequest WeekRequest(string repeat, DateOnly origin) => new()
    {
        SubjectName = repeat,
        LessonTypeCode = "Lecture",
        Room = repeat == "Numerator" ? "1" : "2",
        GroupNames = ["ИС-21"],
        Repeat = repeat,
        DayOfWeek = (int)DayOfWeek.Monday,
        AcademicWeekStart = origin,
        StartTime = new TimeOnly(9, 0),
        EndTime = new TimeOnly(10, 0),
        ValidFrom = new DateOnly(2026, 12, 7),
        ValidTo = new DateOnly(2026, 12, 21)
    };

    private static JsonSerializerOptions Json() => new(JsonSerializerDefaults.Web);
}

internal static class TestTokens
{
    private static readonly object Gate = new();
    private static RSA? _key;

    public static string Create(string userId)
    {
        lock (Gate)
        {
            _key ??= LoadKey();
            var credentials = new SigningCredentials(
                new RsaSecurityKey(_key) { KeyId = "smart-university-identity" },
                SecurityAlgorithms.RsaSha256);
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, userId),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new(ClaimTypes.NameIdentifier, userId),
                new(ClaimTypes.Name, userId),
                new(ClaimTypes.Role, "Teacher"),
                new("role", "Teacher")
            };
            var token = new JwtSecurityToken(
                issuer: "SmartUniversity.Identity",
                audience: "SmartUniversity",
                claims: claims,
                notBefore: DateTime.UtcNow.AddMinutes(-1),
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    private static RSA LoadKey()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "SmartUniversity.Identity.Api", "Keys", "jwt-private.pem");
            if (File.Exists(candidate))
            {
                var rsa = RSA.Create();
                rsa.ImportFromPem(File.ReadAllText(candidate));
                return rsa;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Не найден приватный ключ Identity для подписи тестовых токенов.");
    }
}
