using SmartUniversity.Schedule.Api.DTOs;
using SmartUniversity.Schedule.Api.Models;

namespace SmartUniversity.Schedule.Api.Services;

public sealed class ServiceResult<T>
{
    public T? Value { get; private init; }

    public string? Detail { get; private init; }

    public string? Title { get; private init; }

    public int StatusCode { get; private init; }

    public IReadOnlyList<LessonDto>? Conflicts { get; private init; }

    public bool IsSuccess => StatusCode is >= 200 and < 300;

    public static ServiceResult<T> Ok(T value) => new()
    {
        Value = value,
        StatusCode = StatusCodes.Status200OK
    };

    public static ServiceResult<T> Created(T value) => new()
    {
        Value = value,
        StatusCode = StatusCodes.Status201Created
    };

    public static ServiceResult<T> NoContent() => new()
    {
        StatusCode = StatusCodes.Status204NoContent
    };

    public static ServiceResult<T> Fail(int statusCode, string title, string detail) => new()
    {
        StatusCode = statusCode,
        Title = title,
        Detail = detail
    };

    public static ServiceResult<T> Conflict(string detail, IReadOnlyList<LessonDto> lessons) => new()
    {
        StatusCode = StatusCodes.Status409Conflict,
        Title = ScheduleRules.ConflictTitle,
        Detail = detail,
        Conflicts = lessons
    };
}
