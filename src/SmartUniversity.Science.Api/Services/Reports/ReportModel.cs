using SmartUniversity.Science.Api.Services.Publications;

namespace SmartUniversity.Science.Api.Services.Reports;

public sealed class ReportRow
{
    public int Number { get; init; }
    public string Title { get; init; } = "";
    public string TypeName { get; init; } = "";
    public string Output { get; init; } = "";
    public string Volume { get; init; } = "";
    public string Coauthors { get; init; } = "";
    public string Bibliography { get; init; } = "";
    public string Authors { get; init; } = "";
    public int? Year { get; init; }
    public string? Doi { get; init; }
    public string? Edn { get; init; }
    public string? Journal { get; init; }
    public string? Language { get; init; }
    public string? Url { get; init; }
    public int? Citations { get; init; }
    public string? CitationSource { get; init; }
    public string Indexing { get; init; } = "";
}

public sealed class ReportModel
{
    public string DocumentTitle { get; init; } = "";
    public List<string> HeaderLines { get; init; } = [];
    public List<string> SummaryLines { get; init; } = [];
    public bool UseTable { get; init; }
    public List<string> Paragraphs { get; init; } = [];
    public List<ReportRow> Rows { get; init; } = [];
    public List<(string Name, string Value)> Statistics { get; init; } = [];
    public int Total { get; init; }
}
