namespace SmartUniversity.Mobile.Core.Configuration;

public static class ServiceNames
{
    public const string Identity = "Identity";
    public const string Schedule = "Schedule";
    public const string DocumentImport = "DocumentImport";
    public const string Elibrary = "Elibrary";
    public const string Science = "Science";
}

public interface IServiceEndpoints
{
    Uri GetBaseAddress(string serviceName);
}

public sealed class ServiceEndpoints : IServiceEndpoints
{
    private readonly Dictionary<string, Uri> _map;

    public ServiceEndpoints(IDictionary<string, string> addresses)
    {
        _map = addresses.ToDictionary(
            x => x.Key,
            x => new Uri(EnsureTrailingSlash(x.Value)),
            StringComparer.OrdinalIgnoreCase);
    }

    public Uri GetBaseAddress(string serviceName)
    {
        if (!_map.TryGetValue(serviceName, out var uri))
        {
            throw new InvalidOperationException($"Адрес сервиса '{serviceName}' не настроен.");
        }

        return uri;
    }

    public static ServiceEndpoints CreateDefault()
    {
        // Android emulator → host machine. Change for physical device / Windows.
#if ANDROID
        const string identity = "http://10.0.2.2:5080/";
        const string schedule = "http://10.0.2.2:5081/";
        const string documentImport = "http://10.0.2.2:5082/";
        const string science = "http://10.0.2.2:5083/";
#else
        const string identity = "http://localhost:5080/";
        const string schedule = "http://localhost:5081/";
        const string documentImport = "http://localhost:5082/";
        const string science = "http://localhost:5083/";
#endif

        return new ServiceEndpoints(new Dictionary<string, string>
        {
            [ServiceNames.Identity] = identity,
            [ServiceNames.Schedule] = schedule,
            [ServiceNames.DocumentImport] = documentImport,
            [ServiceNames.Elibrary] = identity,
            [ServiceNames.Science] = science
        });
    }

    private static string EnsureTrailingSlash(string value)
        => value.EndsWith('/') ? value : value + "/";
}
