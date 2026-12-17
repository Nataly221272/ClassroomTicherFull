namespace SmartUniversity.Identity.Api.Options;

public sealed class PhotoStorageOptions
{
    public const string SectionName = "PhotoStorage";

    public string RootPath { get; set; } = "wwwroot/uploads/photos";
    public long MaxFileSizeBytes { get; set; } = 2 * 1024 * 1024;
    public string[] AllowedContentTypes { get; set; } = ["image/jpeg", "image/png", "image/webp"];
}
