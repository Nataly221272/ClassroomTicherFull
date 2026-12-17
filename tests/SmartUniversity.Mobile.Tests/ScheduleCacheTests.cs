using SmartUniversity.Mobile.Modules.Schedule.Models;
using SmartUniversity.Mobile.Modules.Schedule.Services;

namespace SmartUniversity.Mobile.Tests;

public sealed class ScheduleCacheTests : IDisposable
{
    private static readonly DateOnly Start = new(2026, 12, 7);
    private readonly string _directory;
    private readonly ScheduleCache _cache;

    public ScheduleCacheTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "su-schedule-cache", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _cache = new ScheduleCache(Path.Combine(_directory, "schedule-cache.db"));
    }

    [Fact]
    public async Task Two_Users_Keep_Separate_Two_Week_Schedules()
    {
        var teacherA = Lessons("teacher-a", Start, 14);
        var teacherB = Lessons("teacher-b", Start.AddDays(14), 2);

        var removed = await _cache.ReplaceRangeAsync("teacher-a", Start, Start.AddDays(13), teacherA);
        await _cache.ReplaceRangeAsync("teacher-b", Start.AddDays(14), Start.AddDays(15), teacherB);
        Assert.Empty(removed);

        var firstWeek = await _cache.ReadRangeAsync("teacher-a", Start, Start.AddDays(6));
        var secondWeek = await _cache.ReadRangeAsync("teacher-a", Start.AddDays(7), Start.AddDays(13));
        Assert.Equal(7, firstWeek.Count);
        Assert.Equal(7, secondWeek.Count);
        Assert.Equal(14, firstWeek.Concat(secondWeek).Select(lesson => lesson.LessonDate).Distinct().Count());
        Assert.Empty(await _cache.ReadRangeAsync("teacher-b", Start, Start.AddDays(13)));
        Assert.Equal(2, (await _cache.ReadAllAsync("teacher-b")).Count);
        Assert.Equal(14, (await _cache.ReadAllAsync("teacher-a")).Count);
    }

    [Fact]
    public async Task Replace_Drops_Missing_Lessons_And_Sync_Time_Stays_Per_User()
    {
        var lessons = Lessons("teacher-a", Start, 14);
        await _cache.ReplaceRangeAsync("teacher-a", Start, Start.AddDays(13), lessons);
        var synced = new DateTimeOffset(2026, 12, 16, 14, 0, 0, TimeSpan.Zero);
        await _cache.SetSyncedAtAsync("teacher-a", synced);
        await _cache.SetSyncedAtAsync("teacher-b", synced.AddHours(1));

        var kept = lessons.Take(13).ToList();
        var removed = await _cache.ReplaceRangeAsync("teacher-a", Start, Start.AddDays(13), kept);
        Assert.Equal(lessons[^1].Id, Assert.Single(removed));
        Assert.Equal(13, (await _cache.ReadAllAsync("teacher-a")).Count);
        Assert.DoesNotContain(await _cache.ReadAllAsync("teacher-a"), lesson => lesson.Id == lessons[^1].Id);
        Assert.Equal(synced, await _cache.GetSyncedAtAsync("teacher-a"));
        Assert.Equal(synced.AddHours(1), await _cache.GetSyncedAtAsync("teacher-b"));
        Assert.Null(await _cache.GetSyncedAtAsync("teacher-c"));
    }

    [Fact]
    public async Task Upsert_Moves_A_Lesson_And_Remove_Deletes_Only_That_User()
    {
        var lesson = Lessons("teacher-a", Start, 1)[0];
        await _cache.UpsertAsync("teacher-a", lesson);
        lesson.LessonDate = Start.AddDays(7);
        lesson.StartsAt = lesson.StartsAt?.AddDays(7);
        await _cache.UpsertAsync("teacher-a", lesson);

        Assert.Empty(await _cache.ReadRangeAsync("teacher-a", Start, Start.AddDays(6)));
        var moved = Assert.Single(await _cache.ReadRangeAsync("teacher-a", Start.AddDays(7), Start.AddDays(13)));
        Assert.Equal(lesson.Id, moved.Id);
        Assert.Equal(Start.AddDays(7), moved.LessonDate);

        await _cache.RemoveAsync("teacher-b", lesson.Id);
        Assert.Single(await _cache.ReadAllAsync("teacher-a"));
        await _cache.RemoveAsync("teacher-a", lesson.Id);
        Assert.Empty(await _cache.ReadAllAsync("teacher-a"));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
            // SQLite may still hold the file until the process exits.
        }
    }

    private static List<LessonModel> Lessons(string owner, DateOnly start, int days)
    {
        var lessons = new List<LessonModel>();
        for (var index = 0; index < days; index++)
        {
            var date = start.AddDays(index);
            lessons.Add(new LessonModel
            {
                Id = Guid.NewGuid(),
                SubjectName = owner + " " + date.ToString("yyyy-MM-dd"),
                LessonTypeCode = "Lecture",
                Room = "101",
                LessonDate = date,
                StartsAt = new DateTimeOffset(date.Year, date.Month, date.Day, 9, 0, 0, TimeSpan.Zero),
                EndsAt = new DateTimeOffset(date.Year, date.Month, date.Day, 10, 30, 0, TimeSpan.Zero),
                Status = "Scheduled",
                Groups = [new LessonGroupModel { GroupName = "ИС-21" }]
            });
        }

        return lessons;
    }
}
