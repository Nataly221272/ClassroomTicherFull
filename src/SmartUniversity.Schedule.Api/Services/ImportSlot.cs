using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class ImportSlot
{
    public required Subject Subject { get; init; }
    public required LessonType Type { get; init; }
    public required Classroom Classroom { get; init; }
    public required IReadOnlyList<StudentGroup> Groups { get; init; }
    public BellSchedule? Bell { get; init; }
    public required DateOnly Date { get; init; }
    public required DateTimeOffset Start { get; init; }
    public required DateTimeOffset End { get; init; }
    public string? Topic { get; init; }
    public string? Notes { get; init; }
}
