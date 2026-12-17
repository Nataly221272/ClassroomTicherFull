namespace SmartUniversity.Science.Api.Models;

public static class ScienceCodes
{
    public const string Manual = "Manual";
    public const string ELibrary = "eLibrary";
    public const string Orcid = "ORCID";
    public const string Crossref = "Crossref";
    public const string OpenAlex = "OpenAlex";
    public const string BibTeX = "BibTeX";
    public const string Ris = "RIS";
    public const string Other = "Other";

    public static readonly string[] Sources = [Manual, ELibrary, Orcid, Crossref, OpenAlex, BibTeX, Ris, Other];

    public static string? Source(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        foreach (var item in Sources)
        {
            if (item.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        return text.ToLowerInvariant() switch
        {
            "elibrary.ru" or "ринц" => ELibrary,
            "bibtex" => BibTeX,
            "ris" => Ris,
            "другой" or "другой источник" => Other,
            "ручной ввод" or "manual" => Manual,
            _ => null
        };
    }

    public static string SourceLabel(string code) => code switch
    {
        Manual => "Ручной ввод",
        ELibrary => "eLIBRARY",
        Orcid => "ORCID",
        Crossref => "Crossref",
        OpenAlex => "OpenAlex",
        BibTeX => "BibTeX",
        Ris => "RIS",
        _ => "Другой источник"
    };

    private static readonly Dictionary<string, string> TypeAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Article"] = "Article",
        ["Научная статья"] = "Article",
        ["CollectionArticle"] = "CollectionArticle",
        ["Статья в сборнике"] = "CollectionArticle",
        ["Conference"] = "Conference",
        ["ConferencePaper"] = "Conference",
        ["Материалы конференции"] = "Conference",
        ["Abstract"] = "Abstract",
        ["Тезисы доклада"] = "Abstract",
        ["Thesis"] = "Abstract",
        ["Monograph"] = "Monograph",
        ["Монография"] = "Monograph",
        ["MonographChapter"] = "MonographChapter",
        ["Глава монографии"] = "MonographChapter",
        ["Textbook"] = "Textbook",
        ["Учебник"] = "Textbook",
        ["StudyGuide"] = "StudyGuide",
        ["Учебное пособие"] = "StudyGuide",
        ["MethodicalGuide"] = "MethodicalGuide",
        ["Учебно-методическое пособие"] = "MethodicalGuide",
        ["MethodicalRecommendations"] = "MethodicalRecommendations",
        ["Методические рекомендации"] = "MethodicalRecommendations",
        ["Patent"] = "Patent",
        ["Патент"] = "Patent",
        ["SoftwareCertificate"] = "SoftwareCertificate",
        ["Свидетельство о регистрации программы"] = "SoftwareCertificate",
        ["Dissertation"] = "Dissertation",
        ["Диссертация"] = "Dissertation",
        ["DissertationAbstract"] = "DissertationAbstract",
        ["Автореферат"] = "DissertationAbstract",
        ["Preprint"] = "Preprint",
        ["Препринт"] = "Preprint",
        ["Other"] = "Other",
        ["Другие публикации"] = "Other"
    };

    public static string? PublicationType(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : TypeAliases.TryGetValue(value.Trim(), out var code) ? code : null;

    public static readonly (int Id, string Code, string Name, string FieldSet)[] TypeSeed =
    [
        (1, "Article", "Научная статья", "Article"),
        (2, "CollectionArticle", "Статья в сборнике", "Article"),
        (3, "Conference", "Материалы конференции", "Conference"),
        (4, "Abstract", "Тезисы доклада", "Conference"),
        (5, "Monograph", "Монография", "Book"),
        (6, "MonographChapter", "Глава монографии", "Book"),
        (7, "Textbook", "Учебник", "Book"),
        (8, "StudyGuide", "Учебное пособие", "Book"),
        (9, "MethodicalGuide", "Учебно-методическое пособие", "Book"),
        (10, "MethodicalRecommendations", "Методические рекомендации", "Book"),
        (11, "Patent", "Патент", "Patent"),
        (12, "SoftwareCertificate", "Свидетельство о регистрации программы", "Patent"),
        (13, "Dissertation", "Диссертация", "Dissertation"),
        (14, "DissertationAbstract", "Автореферат", "Dissertation"),
        (15, "Preprint", "Препринт", "Preprint"),
        (16, "Other", "Другие публикации", "Generic")
    ];

    private static readonly Dictionary<string, string> IndexAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["RINC"] = "RINC",
        ["РИНЦ"] = "RINC",
        ["RincCore"] = "RincCore",
        ["RINC_CORE"] = "RincCore",
        ["Ядро РИНЦ"] = "RincCore",
        ["VAK"] = "VAK",
        ["ВАК"] = "VAK",
        ["Scopus"] = "Scopus",
        ["WoS"] = "WoS",
        ["WOS"] = "WoS",
        ["Web of Science"] = "WoS",
        ["WebOfScience"] = "WoS",
        ["RSCI"] = "RSCI",
        ["Other"] = "Other",
        ["Другие"] = "Other",
        ["Другие категории"] = "Other"
    };

    public static string? Index(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : IndexAliases.TryGetValue(value.Trim(), out var code) ? code : null;

    public static string IndexLabel(string code) => code switch
    {
        "RINC" => "РИНЦ",
        "RincCore" => "Ядро РИНЦ",
        "VAK" => "ВАК",
        "Scopus" => "Scopus",
        "WoS" => "Web of Science",
        "RSCI" => "RSCI",
        _ => "Другие категории"
    };

    private static readonly Dictionary<string, string> StatusAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Confirmed"] = "Confirmed",
        ["Подтверждено"] = "Confirmed",
        ["NotConfirmed"] = "NotConfirmed",
        ["Не подтверждено"] = "NotConfirmed",
        ["Unknown"] = "Unknown",
        ["Нет сведений"] = "Unknown"
    };

    public static string? IndexStatus(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : StatusAliases.TryGetValue(value.Trim(), out var code) ? code : null;

    public static string StatusLabel(string code) => code switch
    {
        "Confirmed" => "Подтверждено",
        "NotConfirmed" => "Не подтверждено",
        _ => "Нет сведений"
    };
}
