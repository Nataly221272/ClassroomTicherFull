namespace SmartUniversity.DocumentImport.Api.Configuration;

public sealed class DocumentImportOptions
{
    public const string SectionName = "DocumentImport";

    public string StoragePath { get; set; } = string.Empty;

    public long MaxFileBytes { get; set; } = 20 * 1024 * 1024;

    public int MaxPages { get; set; } = 30;

    public int MaxConcurrentJobs { get; set; } = 2;

    public int ProcessingTimeoutSeconds { get; set; } = 120;

    public int DefaultUtcOffsetMinutes { get; set; } = 120;

    public bool EnableWorker { get; set; } = true;

    public string IdentityBaseUrl { get; set; } = "http://localhost:5080/";

    public string ScheduleBaseUrl { get; set; } = "http://localhost:5081/";
}
