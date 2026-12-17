using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SmartUniversity.DocumentImport.Api.Configuration;

namespace SmartUniversity.DocumentImport.Api.Services;

public sealed class StoredUpload
{
    public string StoredFileName { get; init; } = string.Empty;
    public string FullPath { get; init; } = string.Empty;
    public string Format { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;
    public long Size { get; init; }
    public string OriginalFileName { get; init; } = string.Empty;
}

public sealed class DocumentStorage(IOptions<DocumentImportOptions> options, IHostEnvironment environment)
{
    public string Root
    {
        get
        {
            var configured = options.Value.StoragePath;
            var path = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(environment.ContentRootPath, "App_Data", "documents")
                : configured;
            Directory.CreateDirectory(path);
            return path;
        }
    }

    public async Task<StoredUpload> SaveAsync(Stream content, string originalFileName, CancellationToken cancellationToken)
    {
        var safeName = Sanitize(originalFileName);
        await using var buffer = new MemoryStream();
        var max = Math.Max(1, options.Value.MaxFileBytes);
        var chunk = new byte[81920];
        while (true)
        {
            var read = await content.ReadAsync(chunk, cancellationToken);
            if (read == 0)
            {
                break;
            }

            if (buffer.Length + read > max)
            {
                throw new DocumentReadException($"Файл больше допустимого размера {max} байт.");
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        if (buffer.Length == 0)
        {
            throw new DocumentReadException("Файл пустой.");
        }

        var bytes = buffer.ToArray();
        var format = FileSignature.Detect(bytes, Path.GetExtension(safeName));
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var stored = Guid.NewGuid().ToString("N") + "." + format;
        var full = Path.Combine(Root, stored);
        await File.WriteAllBytesAsync(full, bytes, cancellationToken);
        return new StoredUpload
        {
            StoredFileName = stored,
            FullPath = full,
            Format = format,
            Sha256 = hash,
            Size = bytes.LongLength,
            OriginalFileName = safeName
        };
    }

    public void DeleteIfOwned(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var full = Path.GetFullPath(path);
        var root = Path.GetFullPath(Root);
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
        {
            return;
        }

        File.Delete(full);
    }

    private static string Sanitize(string name)
    {
        var file = Path.GetFileName(name);
        if (string.IsNullOrWhiteSpace(file))
        {
            return "document";
        }

        file = Regex.Replace(file, @"[^\w.\- ()\p{L}\p{N}]", "_");
        return file.Length <= 180 ? file : file[..180];
    }
}

public static class FileSignature
{
    public static string Detect(byte[] bytes, string extension)
    {
        var ext = extension.Trim().TrimStart('.').ToLowerInvariant();
        var kind = Kind(bytes);
        if (kind is null)
        {
            throw new DocumentReadException("Формат файла не поддерживается. Нужны DOCX или XLSX.");
        }

        if (ext.Length > 0 && ext != kind)
        {
            throw new DocumentReadException("Содержимое файла не соответствует расширению ." + ext + ".");
        }

        return kind;
    }

    private static string? Kind(byte[] bytes)
    {
        if (bytes.Length >= 4 && bytes[0] == (byte)'P' && bytes[1] == (byte)'K')
        {
            try
            {
                using var stream = new MemoryStream(bytes, writable: false);
                using var zip = new System.IO.Compression.ZipArchive(stream, System.IO.Compression.ZipArchiveMode.Read);
                var names = zip.Entries.Select(x => x.FullName.Replace('\\', '/')).ToList();
                if (names.Any(x => x.Equals("word/document.xml", StringComparison.OrdinalIgnoreCase)))
                {
                    return "docx";
                }

                if (names.Any(x => x.Equals("xl/workbook.xml", StringComparison.OrdinalIgnoreCase)))
                {
                    return "xlsx";
                }
            }
            catch (InvalidDataException)
            {
                throw new DocumentReadException("Файл похож на архив Office, но он повреждён.");
            }
        }

        return null;
    }
}
