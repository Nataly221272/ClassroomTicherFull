namespace SmartUniversity.Science.Api.Configuration;

public sealed class ScienceOptions
{
    public const string SectionName = "Science";

    public int MaxImportItems { get; set; } = 500;
}

public sealed class BibliographyRules
{
    public const string SectionName = "Bibliography";

    public string ElementSeparator { get; set; } = ". — ";

    public string AreaSeparator { get; set; } = " // ";

    public string ResponsibilitySeparator { get; set; } = " / ";

    public string PublisherSeparator { get; set; } = " : ";
}
