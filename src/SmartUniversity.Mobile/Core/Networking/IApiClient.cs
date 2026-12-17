namespace SmartUniversity.Mobile.Core.Networking;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string serviceName, string relativeUrl, CancellationToken cancellationToken = default);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default);
    Task PostAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default);
    Task DeleteAsync(string serviceName, string relativeUrl, CancellationToken cancellationToken = default);
    Task<TResponse?> PostMultipartAsync<TResponse>(string serviceName, string relativeUrl, MultipartFormDataContent content, CancellationToken cancellationToken = default);
    Task<byte[]> PostForBytesAsync<TRequest>(string serviceName, string relativeUrl, TRequest body, CancellationToken cancellationToken = default);
}
