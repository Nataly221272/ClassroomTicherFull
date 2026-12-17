using System.Text.Json;
using SmartUniversity.Mobile.Core.Configuration;
using SmartUniversity.Mobile.Core.Networking;
using SmartUniversity.Mobile.Modules.DocumentImport.Models;

namespace SmartUniversity.Mobile.Modules.DocumentImport.Services;

public sealed class DocumentImportApiService(IApiClient api)
{
    public async Task<DocumentItem> UploadAsync(string fileName, byte[] bytes, string contentType, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(file, "file", fileName);
        var document = await api.PostMultipartAsync<DocumentItem>(ServiceNames.DocumentImport, "api/documents/upload", content, cancellationToken);
        return document ?? throw new ApiException("Сервер не вернул карточку документа.");
    }

    public Task<ImportJobItem?> StartAsync(Guid documentId, string? templateType, DateOnly? from, DateOnly? to, string? alias, CancellationToken cancellationToken = default)
    {
        var aliases = string.IsNullOrWhiteSpace(alias) ? null : new[] { alias.Trim() };
        return api.PostAsync<object, ImportJobItem>(ServiceNames.DocumentImport, "api/import/start", new
        {
            documentId,
            templateType,
            periodFrom = from,
            periodTo = to,
            aliases
        }, cancellationToken);
    }

    public Task<ImportJobItem?> StatusAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        api.GetAsync<ImportJobItem>(ServiceNames.DocumentImport, "api/import/status/" + jobId, cancellationToken);

    public Task<ImportResultItem?> ResultAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        api.GetAsync<ImportResultItem>(ServiceNames.DocumentImport, "api/import/result/" + jobId, cancellationToken);

    public Task<ImportJobItem?> UpdateAsync(Guid jobId, object body, CancellationToken cancellationToken = default) =>
        api.PutAsync<object, ImportJobItem>(ServiceNames.DocumentImport, "api/import/result/" + jobId, body, cancellationToken);

    public Task<ImportJobItem?> ConfirmAsync(Guid jobId, IReadOnlyCollection<Guid> lessonIds, bool confirmRecognized, CancellationToken cancellationToken = default) =>
        api.PostAsync<object, ImportJobItem>(ServiceNames.DocumentImport, "api/import/confirm/" + jobId, new
        {
            lessonIds,
            confirmRecognized
        }, cancellationToken);

    public Task<SendResultItem?> SendAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        api.PostAsync<object, SendResultItem>(ServiceNames.DocumentImport, "api/import/send/" + jobId, new { }, cancellationToken);

    public Task<List<ImportJobItem>?> HistoryAsync(CancellationToken cancellationToken = default) =>
        api.GetAsync<List<ImportJobItem>>(ServiceNames.DocumentImport, "api/import/history", cancellationToken);

    public Task<ImportJobItem?> RetryAsync(Guid jobId, CancellationToken cancellationToken = default) =>
        api.PostAsync<object, ImportJobItem>(ServiceNames.DocumentImport, "api/import/retry/" + jobId, new { }, cancellationToken);

    public static bool TryReadDuplicate(ApiException exception, out Guid documentId, out Guid? jobId)
    {
        documentId = Guid.Empty;
        jobId = null;
        if (exception.StatusCode != 409 || string.IsNullOrWhiteSpace(exception.ProblemDetail))
        {
            return false;
        }

        try
        {
            using var json = JsonDocument.Parse(exception.ProblemDetail);
            if (!json.RootElement.TryGetProperty("documentId", out var id) || !id.TryGetGuid(out documentId))
            {
                return false;
            }

            if (json.RootElement.TryGetProperty("latestJobId", out var latest) && latest.ValueKind == JsonValueKind.String && latest.TryGetGuid(out var parsed))
            {
                jobId = parsed;
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
