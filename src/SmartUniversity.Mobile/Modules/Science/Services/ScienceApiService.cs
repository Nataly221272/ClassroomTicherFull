using System.Text.Json.Nodes;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.Science.Models;

namespace SmartUniversity.Mobile.Modules.Science.Services;

public sealed class ScienceApiService
{
    private readonly IApiClient _api;

    public ScienceApiService(IApiClient api) => _api = api;

    public Task<SciencePage?> ListAsync(string? search, int? year, string? type, CancellationToken cancellationToken = default)
    {
        var parts = new List<string> { "page=1", "pageSize=100", "sort=year" };
        if (!string.IsNullOrWhiteSpace(search))
        {
            parts.Add("search=" + Uri.EscapeDataString(search.Trim()));
        }

        if (year is int value)
        {
            parts.Add("year=" + value);
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            parts.Add("type=" + Uri.EscapeDataString(type));
        }

        return _api.GetAsync<SciencePage>(ServiceNames.Science, "api/publications?" + string.Join('&', parts), cancellationToken);
    }

    public Task<List<ScienceType>?> TypesAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<List<ScienceType>>(ServiceNames.Science, "api/publications/types", cancellationToken);

    public Task<ScienceWorkDetails?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.GetAsync<ScienceWorkDetails>(ServiceNames.Science, "api/publications/" + id.ToString("D"), cancellationToken);

    public Task<ScienceWorkDetails?> CreateAsync(ScienceWrite body, CancellationToken cancellationToken = default)
        => _api.PostAsync<ScienceWrite, ScienceWorkDetails>(ServiceNames.Science, "api/publications", body, cancellationToken);

    public Task<ScienceWorkDetails?> UpdateAsync(Guid id, ScienceWrite body, CancellationToken cancellationToken = default)
        => _api.PutAsync<ScienceWrite, ScienceWorkDetails>(ServiceNames.Science, "api/publications/" + id.ToString("D"), body, cancellationToken);

    public Task<ScienceWorkDetails?> UpdatePersonalAsync(Guid id, SciencePersonal body, CancellationToken cancellationToken = default)
        => _api.PutAsync<SciencePersonal, ScienceWorkDetails>(ServiceNames.Science, "api/publications/" + id.ToString("D") + "/personal", body, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.DeleteAsync(ServiceNames.Science, "api/publications/" + id.ToString("D"), cancellationToken);

    public Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
        => _api.PostAsync(ServiceNames.Science, "api/publications/" + id.ToString("D") + "/archive", new { }, cancellationToken);

    public Task<ScienceStatistics?> StatisticsAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<ScienceStatistics>(ServiceNames.Science, "api/science/statistics", cancellationToken);

    public Task<List<ScienceDuplicate>?> DuplicatesAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<List<ScienceDuplicate>>(ServiceNames.Science, "api/publications/duplicates", cancellationToken);

    public Task<ScienceDuplicate?> ResolveAsync(Guid id, string action, CancellationToken cancellationToken = default)
        => _api.PostAsync<ScienceResolve, ScienceDuplicate>(ServiceNames.Science, "api/publications/duplicates/resolve", new ScienceResolve { CandidateId = id, Action = action }, cancellationToken);

    public Task<List<ScienceImportResult>?> ImportHistoryAsync(CancellationToken cancellationToken = default)
        => _api.GetAsync<List<ScienceImportResult>>(ServiceNames.Science, "api/publications/import/history", cancellationToken);

    public Task<ScienceImportResult?> ImportAsync(JsonNode body, CancellationToken cancellationToken = default)
        => _api.PostAsync<JsonNode, ScienceImportResult>(ServiceNames.Science, "api/publications/import", body, cancellationToken);

    public Task<byte[]> ReportAsync(string path, ScienceReportRequest body, CancellationToken cancellationToken = default)
        => _api.PostForBytesAsync(ServiceNames.Science, path, body, cancellationToken);
}
