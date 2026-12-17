using System.Text.Json;

namespace SmartUniversity.Science.Api.Services.Validation;

public static class ScienceRules
{
    public const int TitleMax = 1000;
    public const int AlternativeTitleMax = 1000;
    public const int NameMax = 300;
    public const int AbstractMax = 8000;
    public const int KeywordsMax = 2000;
    public const int UrlMax = 2000;
    public const int DoiMax = 255;
    public const int EdnMax = 64;
    public const int IsbnMax = 32;
    public const int LanguageMax = 16;
    public const int CommentMax = 2000;
    public const int ShortMax = 120;
    public const int BatchIdMax = 200;
    public const int AuthorsMax = 50;

    public static string? Url(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        if (text.Length > UrlMax || text.Any(char.IsControl))
        {
            return "Ссылка слишком длинная или содержит недопустимые символы.";
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            return "Ссылка должна начинаться с http:// или https://.";
        }

        return null;
    }

    public static string? Year(int? year)
    {
        if (year is null)
        {
            return null;
        }

        return year is >= 1400 and <= 2200 ? null : "Год публикации должен быть в диапазоне 1400–2200.";
    }

    public static string? PageCount(int? count)
        => count is < 0 ? "Количество страниц не может быть отрицательным." : null;

    public static string? Citation(int? count)
        => count is < 0 ? "Количество цитирований не может быть отрицательным. Неизвестное значение передавайте как null, а не как ноль и не как отрицательное число." : null;

    public static bool IsSafeText(string? value, int max)
    {
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        return value.Length <= max && value.All(ch => !char.IsControl(ch) || ch is '\n' or '\r' or '\t');
    }
}

public static class FieldProtection
{
    public const string Title = "Title";
    public const string AlternativeTitle = "AlternativeTitle";
    public const string PublicationTypeId = "PublicationTypeId";
    public const string PublicationYear = "PublicationYear";
    public const string PublicationDate = "PublicationDate";
    public const string JournalId = "JournalId";
    public const string Publisher = "Publisher";
    public const string PublicationCity = "PublicationCity";
    public const string Country = "Country";
    public const string Volume = "Volume";
    public const string Issue = "Issue";
    public const string PagesFrom = "PagesFrom";
    public const string PagesTo = "PagesTo";
    public const string PageCount = "PageCount";
    public const string Doi = "Doi";
    public const string Edn = "Edn";
    public const string Isbn = "Isbn";
    public const string Issn = "Issn";
    public const string Language = "Language";
    public const string Abstract = "Abstract";
    public const string Keywords = "Keywords";
    public const string Url = "Url";
    public const string Authors = "Authors";
    public const string IsDeleted = "IsDeleted";

    public static HashSet<string> Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<string>>(json) ?? [];
            return new HashSet<string>(items, StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }
    }

    public static string Write(IEnumerable<string> fields)
        => JsonSerializer.Serialize(fields.Distinct(StringComparer.Ordinal).OrderBy(x => x, StringComparer.Ordinal));
}

public static class ScienceClock
{
    public static DateTime UtcNow() => DateTime.UtcNow;

    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
