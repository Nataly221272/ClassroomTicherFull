using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SmartUniversity.Schedule.Api.DTOs;

namespace SmartUniversity.Schedule.Tests;

public sealed class ImportTests
{
    private static readonly Guid ClientBatchId = Guid.Parse("3f1c2a40-7b6e-4d18-9c55-0a1b2c3d4e5f");

    [Fact]
    public async Task Import_Without_Token_Returns_Unauthorized()
    {
        using var factory = new ScheduleApiFactory();
        using var client = factory.CreateClient();
        var response = await PostRawAsync(client, await ReadFixtureAsync("recognized-week.json"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Fixture_Creates_Lessons_And_Reuses_Catalogs()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var imported = await ImportFixtureAsync(client, "recognized-week.json");
        Assert.Equal(2, imported.Created);
        Assert.Equal(0, imported.Updated);
        Assert.Equal(0, imported.Skipped);
        Assert.Equal(0, imported.Ambiguous);
        Assert.Equal(0, imported.Errors);
        Assert.Equal(2, imported.ItemsImported);
        Assert.Equal(2, imported.Items.Count);
        Assert.All(imported.Items, item => Assert.Equal("Created", item.Outcome));

        var lessons = await PeriodAsync(client);
        Assert.Equal(2, lessons.Count);
        Assert.Contains(lessons, x => x.ExternalId == "univ-2026-inf-mon-1" && x.SubjectName == "Информатика" && x.Topic == "Введение");
        Assert.Contains(lessons, x => x.ExternalId == "univ-2026-db-wed-1" && x.Room == "204" && x.Groups.Any(g => g.GroupName == "ИС-21"));

        var subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/subjects", Json());
        var groups = await client.GetFromJsonAsync<List<StudentGroupDto>>("/api/groups", Json());
        var rooms = await client.GetFromJsonAsync<List<ClassroomDto>>("/api/classrooms", Json());
        Assert.NotNull(subjects);
        Assert.NotNull(groups);
        Assert.NotNull(rooms);
        Assert.Equal(2, subjects.Count);
        Assert.Single(groups);
        Assert.Equal(2, rooms.Count);

        var history = await client.GetFromJsonAsync<List<LessonChangeHistoryDto>>($"/api/lessons/{imported.LessonIds[0]}/history", Json());
        Assert.NotNull(history);
        Assert.Contains(history, x => x.ChangeType == "Imported");

        var again = await ImportFixtureAsync(client, "recognized-week-update.json");
        Assert.Equal(1, again.Updated);
        Assert.Equal(1, again.Skipped);
        Assert.Equal(0, again.Created);
        Assert.Equal("Алгоритмы", (await PeriodAsync(client)).Single(x => x.ExternalId == "univ-2026-inf-mon-1").Topic);
        Assert.Equal("Нормализация", (await PeriodAsync(client)).Single(x => x.ExternalId == "univ-2026-db-wed-1").Topic);

        subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/subjects", Json());
        Assert.NotNull(subjects);
        Assert.Equal(2, subjects.Count);
    }

    [Fact]
    public async Task Replay_Same_Key_Does_Not_Duplicate()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var json = await ReadFixtureAsync("recognized-week.json");

        var firstResponse = await PostRawAsync(client, json);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var first = await ReadResultAsync(firstResponse);

        var secondResponse = await PostRawAsync(client, json);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var second = await ReadResultAsync(secondResponse);
        Assert.Equal(first.BatchId, second.BatchId);
        Assert.Equal(first.LessonIds, second.LessonIds);

        var altered = JsonNode.Parse(json)!.AsObject();
        altered["source"] = "другой источник";
        altered["lessons"]![0]!["topic"] = "Не должно записаться";
        var replay = await PostRawAsync(client, altered.ToJsonString());
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        var replayed = await ReadResultAsync(replay);
        Assert.Equal(first.BatchId, replayed.BatchId);
        Assert.Equal("Введение", (await PeriodAsync(client)).Single(x => x.ExternalId == "univ-2026-inf-mon-1").Topic);
        Assert.Equal(2, (await PeriodAsync(client)).Count);

        var batches = await client.GetFromJsonAsync<List<ImportBatchDto>>("/api/schedule/import/history", Json());
        Assert.NotNull(batches);
        Assert.Single(batches);
        Assert.Equal("week-2026-12-07", batches[0].IdempotencyKey);
    }

    [Fact]
    public async Task Ambiguous_ExternalId_Does_Not_Merge()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var imported = await ImportFixtureAsync(client, "ambiguous-external-id.json");
        Assert.Equal(0, imported.Created);
        Assert.Equal(2, imported.Ambiguous);
        Assert.Empty(imported.LessonIds);
        Assert.All(imported.Items, item =>
        {
            Assert.Equal("Ambiguous", item.Outcome);
            Assert.Equal("sheet-row-dup", item.ExternalId);
            Assert.Null(item.LessonId);
        });
        Assert.Empty(await PeriodAsync(client));
    }

    [Fact]
    public async Task Lessons_Absent_From_Upload_Stay()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        await ImportFixtureAsync(client, "recognized-week.json");

        var partial = await ImportFixtureAsync(client, "partial-upload.json");
        Assert.Equal(0, partial.Created);
        Assert.Equal(1, partial.Skipped);
        Assert.Equal(0, partial.Updated);

        var lessons = await PeriodAsync(client);
        Assert.Equal(2, lessons.Count);
        Assert.Contains(lessons, x => x.ExternalId == "univ-2026-db-wed-1" && x.Topic == "Нормализация");
    }

    [Fact]
    public async Task Invalid_Item_Does_Not_Reject_The_Valid_One()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var imported = await ImportFixtureAsync(client, "invalid-item.json");
        Assert.Equal(1, imported.Created);
        Assert.Equal(1, imported.Errors);
        Assert.Equal("Created", imported.Items[0].Outcome);
        Assert.Equal("Error", imported.Items[1].Outcome);
        Assert.Equal("univ-2026-phys-bad", imported.Items[1].ExternalId);

        var lessons = await PeriodAsync(client);
        Assert.Single(lessons);
        Assert.Equal("univ-2026-math-1", lessons[0].ExternalId);
    }

    [Fact]
    public async Task Client_Batch_Is_Stored_And_Hidden_From_Another_Owner()
    {
        using var factory = new ScheduleApiFactory();
        using var owner = Client(factory, "teacher-a");
        using var other = Client(factory, "teacher-b");

        var imported = await ImportFixtureAsync(owner, "client-batch.json");
        Assert.Equal(ClientBatchId, imported.BatchId);
        Assert.Equal(1, imported.Created);

        var batches = await owner.GetFromJsonAsync<List<ImportBatchDto>>("/api/schedule/import/history", Json());
        Assert.NotNull(batches);
        Assert.Equal(ClientBatchId, batches[0].Id);

        var foreign = await PostRawAsync(other, await ReadFixtureAsync("client-batch.json"));
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Empty(await PeriodAsync(other));
        Assert.Single(await PeriodAsync(owner));

        var mismatch = JsonNode.Parse(await ReadFixtureAsync("client-batch.json"))!.AsObject();
        mismatch["idempotencyKey"] = "другой-ключ";
        var mismatched = await PostRawAsync(owner, mismatch.ToJsonString());
        Assert.Equal(HttpStatusCode.BadRequest, mismatched.StatusCode);
        var stillOne = await owner.GetFromJsonAsync<List<ImportBatchDto>>("/api/schedule/import/history", Json());
        Assert.NotNull(stillOne);
        Assert.Single(stillOne);
    }

    [Fact]
    public async Task Manual_Edit_Is_Skipped_Until_Overwrite()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var imported = await ImportFixtureAsync(client, "recognized-week.json");
        var lessonId = imported.Items.Single(x => x.ExternalId == "univ-2026-inf-mon-1").LessonId!.Value;

        var edit = await client.PutAsJsonAsync($"/api/lessons/{lessonId}", new UpdateLessonRequest { Topic = "Своя тема" });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        var skipped = await ImportFixtureAsync(client, "recognized-week-update.json");
        var protectedItem = skipped.Items.Single(x => x.ExternalId == "univ-2026-inf-mon-1");
        Assert.Equal("Skipped", protectedItem.Outcome);
        Assert.Equal(lessonId, protectedItem.LessonId);
        Assert.Equal("Своя тема", (await PeriodAsync(client)).Single(x => x.Id == lessonId).Topic);

        var overwrite = JsonNode.Parse(await ReadFixtureAsync("recognized-week-update.json"))!.AsObject();
        overwrite["idempotencyKey"] = "week-2026-12-07-rev3";
        overwrite["overwriteManualEdits"] = true;
        var response = await PostRawAsync(client, overwrite.ToJsonString());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var updated = await ReadResultAsync(response);
        Assert.Equal("Updated", updated.Items.Single(x => x.ExternalId == "univ-2026-inf-mon-1").Outcome);
        Assert.Equal("Алгоритмы", (await PeriodAsync(client)).Single(x => x.Id == lessonId).Topic);
        Assert.Equal(2, (await PeriodAsync(client)).Count);
    }

    [Fact]
    public async Task Overwrite_Keeps_Completed_Status()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");
        var imported = await ImportFixtureAsync(client, "recognized-week.json");
        var lessonId = imported.Items.Single(x => x.ExternalId == "univ-2026-inf-mon-1").LessonId!.Value;

        var complete = await client.PostAsync($"/api/lessons/{lessonId}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        var skipped = await ImportFixtureAsync(client, "recognized-week-update.json");
        Assert.Equal("Skipped", skipped.Items.Single(x => x.ExternalId == "univ-2026-inf-mon-1").Outcome);
        Assert.Equal("Completed", (await PeriodAsync(client)).Single(x => x.Id == lessonId).Status);

        var overwrite = JsonNode.Parse(await ReadFixtureAsync("recognized-week-update.json"))!.AsObject();
        overwrite["idempotencyKey"] = "week-2026-12-07-completed";
        overwrite["overwriteManualEdits"] = true;
        var response = await PostRawAsync(client, overwrite.ToJsonString());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var lesson = (await PeriodAsync(client)).Single(x => x.Id == lessonId);
        Assert.Equal("Алгоритмы", lesson.Topic);
        Assert.Equal("Completed", lesson.Status);
    }

    [Fact]
    public async Task Overlap_Is_An_Item_Error_Unless_Confirmed()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var blocked = await ImportFixtureAsync(client, "overlap.json");
        Assert.Equal(1, blocked.Created);
        Assert.Equal(1, blocked.Errors);
        Assert.Equal("Created", blocked.Items[0].Outcome);
        Assert.Equal("Error", blocked.Items[1].Outcome);
        Assert.Single(await PeriodAsync(client));

        var confirmed = JsonNode.Parse(await ReadFixtureAsync("overlap.json"))!.AsObject();
        confirmed["idempotencyKey"] = "overlap-confirmed";
        confirmed["confirmConflicts"] = true;
        var response = await PostRawAsync(client, confirmed.ToJsonString());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await ReadResultAsync(response);
        Assert.Equal(1, saved.Created);
        Assert.Equal(1, saved.Skipped);
        Assert.Equal(0, saved.Errors);
        Assert.Equal(2, (await PeriodAsync(client)).Count);
    }

    [Fact]
    public async Task ExternalId_Is_Unique_For_The_Owner()
    {
        using var factory = new ScheduleApiFactory();
        using var owner = Client(factory, "teacher-a");
        using var other = Client(factory, "teacher-b");
        await ImportFixtureAsync(owner, "recognized-week.json");

        var duplicate = await owner.PostAsJsonAsync("/api/lessons", new CreateLessonRequest
        {
            SubjectName = "Информатика",
            LessonTypeCode = "Lecture",
            Room = "101",
            GroupNames = ["ИС-21"],
            LessonDate = new DateOnly(2026, 12, 15),
            StartsAt = new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.Zero),
            EndsAt = new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.Zero),
            ExternalId = "univ-2026-inf-mon-1"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(2, (await PeriodAsync(owner)).Count);

        var copied = await ImportFixtureAsync(other, "recognized-week.json");
        Assert.Equal(2, copied.Created);
        Assert.Equal(2, (await PeriodAsync(other)).Count);
        Assert.Equal(2, (await PeriodAsync(owner)).Count);
    }

    [Fact]
    public async Task Empty_Or_Oversized_Package_Is_Rejected()
    {
        using var factory = new ScheduleApiFactory();
        using var client = Client(factory, "teacher-a");

        var empty = await client.PostAsJsonAsync("/api/schedule/import", new ImportScheduleRequest
        {
            Source = "empty.json",
            Lessons = []
        });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        var lessons = Enumerable.Range(0, 101).Select(index => new CreateLessonRequest
        {
            SubjectName = "Информатика",
            LessonTypeCode = "Lecture",
            Room = "101",
            GroupNames = ["ИС-21"],
            LessonDate = new DateOnly(2026, 12, 7),
            StartsAt = new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.Zero),
            EndsAt = new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero),
            ExternalId = $"bulk-{index}"
        }).ToList();
        var oversized = await client.PostAsJsonAsync("/api/schedule/import", new ImportScheduleRequest
        {
            Source = "bulk.json",
            Lessons = lessons
        });
        Assert.Equal(HttpStatusCode.BadRequest, oversized.StatusCode);
        Assert.Empty(await PeriodAsync(client));
    }

    private static HttpClient Client(ScheduleApiFactory factory, string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Create(userId));
        return client;
    }

    private static string FixturePath(string name) =>
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "import", name);

    private static async Task<string> ReadFixtureAsync(string name)
    {
        var path = FixturePath(name);
        Assert.True(File.Exists(path), path);
        return await File.ReadAllTextAsync(path);
    }

    private static Task<HttpResponseMessage> PostRawAsync(HttpClient client, string json) =>
        client.PostAsync("/api/schedule/import", new StringContent(json, Encoding.UTF8, "application/json"));

    private static async Task<ImportResultDto> ImportFixtureAsync(HttpClient client, string name)
    {
        var response = await PostRawAsync(client, await ReadFixtureAsync(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadResultAsync(response);
    }

    private static async Task<ImportResultDto> ReadResultAsync(HttpResponseMessage response)
    {
        var result = await response.Content.ReadFromJsonAsync<ImportResultDto>(Json());
        Assert.NotNull(result);
        return result;
    }

    private static async Task<List<LessonDto>> PeriodAsync(HttpClient client)
    {
        var lessons = await client.GetFromJsonAsync<List<LessonDto>>("/api/schedule/period?from=2026-12-01&to=2026-12-31", Json());
        Assert.NotNull(lessons);
        return lessons;
    }

    private static JsonSerializerOptions Json() => new(JsonSerializerDefaults.Web);
}
