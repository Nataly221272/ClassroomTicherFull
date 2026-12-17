using System.Globalization;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Schedule.Models;

namespace SmartUniversity.Mobile.Modules.Schedule.Services;

public sealed class ScheduleApiService
{
    private readonly IApiClient _api;

    public ScheduleApiService(IApiClient api) => _api = api;

    public async Task<IReadOnlyList<LessonModel>> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<LessonModel>>(ServiceNames.Schedule, $"api/schedule/day?date={Format(date)}", cancellationToken) ?? [];

    public async Task<IReadOnlyList<LessonModel>> GetWeekAsync(DateOnly date, CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<LessonModel>>(ServiceNames.Schedule, $"api/schedule/week?date={Format(date)}", cancellationToken) ?? [];

    public async Task<IReadOnlyList<LessonModel>> GetPeriodAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<LessonModel>>(ServiceNames.Schedule, $"api/schedule/period?from={Format(from)}&to={Format(to)}", cancellationToken) ?? [];

    public Task<LessonModel?> GetLessonAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.GetAsync<LessonModel>(ServiceNames.Schedule, $"api/lessons/{id:D}", cancellationToken);

    public Task<LessonModel?> CreateAsync(CreateLessonBody body, CancellationToken cancellationToken = default)
        => _api.PostAsync<CreateLessonBody, LessonModel>(ServiceNames.Schedule, "api/lessons", body, cancellationToken);

    public Task<LessonModel?> UpdateAsync(Guid id, UpdateLessonBody body, CancellationToken cancellationToken = default)
        => _api.PutAsync<UpdateLessonBody, LessonModel>(ServiceNames.Schedule, $"api/lessons/{id:D}", body, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.DeleteAsync(ServiceNames.Schedule, $"api/lessons/{id:D}", cancellationToken);

    public Task<LessonModel?> CancelAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.PostAsync<object, LessonModel>(ServiceNames.Schedule, $"api/lessons/{id:D}/cancel", new { }, cancellationToken);

    public Task<LessonModel?> CompleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.PostAsync<object, LessonModel>(ServiceNames.Schedule, $"api/lessons/{id:D}/complete", new { }, cancellationToken);

    public async Task<IReadOnlyList<LessonTypeModel>> GetLessonTypesAsync(CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<LessonTypeModel>>(ServiceNames.Schedule, "api/lesson-types", cancellationToken) ?? [];

    public async Task<IReadOnlyList<BellScheduleModel>> GetBellsAsync(CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<BellScheduleModel>>(ServiceNames.Schedule, "api/bell-schedule", cancellationToken) ?? [];

    public async Task<IReadOnlyList<ImportBatchModel>> GetImportHistoryAsync(CancellationToken cancellationToken = default)
        => await _api.GetAsync<List<ImportBatchModel>>(ServiceNames.Schedule, "api/schedule/import/history", cancellationToken) ?? [];

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
