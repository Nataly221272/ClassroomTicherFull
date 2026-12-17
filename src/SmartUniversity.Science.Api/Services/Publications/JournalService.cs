using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Publications;
using SmartUniversity.Science.Api.Services.Validation;

namespace SmartUniversity.Science.Api.Services.Publications;

public sealed class JournalService
{
    public static Journal? Find(IEnumerable<Journal> journals, string? name, string? issn, string? eissn, string? publisher, string? country)
    {
        var issnKey = BibliographicNormalizer.Issn(issn);
        var eissnKey = BibliographicNormalizer.Issn(eissn);
        if (issnKey is not null)
        {
            var byIssn = journals.FirstOrDefault(journal => journal.IssnNormalized == issnKey || journal.EissnNormalized == issnKey);
            if (byIssn is not null)
            {
                return byIssn;
            }
        }

        if (eissnKey is not null)
        {
            var byEissn = journals.FirstOrDefault(journal => journal.IssnNormalized == eissnKey || journal.EissnNormalized == eissnKey);
            if (byEissn is not null)
            {
                return byEissn;
            }
        }

        var nameKey = BibliographicNormalizer.Title(name);
        if (nameKey.Length == 0)
        {
            return null;
        }

        foreach (var journal in journals.Where(item => BibliographicNormalizer.Title(item.Name) == nameKey))
        {
            if (issnKey is not null && journal.IssnNormalized is not null && journal.IssnNormalized != issnKey)
            {
                continue;
            }

            var publisherMatch = !string.IsNullOrWhiteSpace(publisher)
                                 && !string.IsNullOrWhiteSpace(journal.Publisher)
                                 && BibliographicNormalizer.Title(publisher) == BibliographicNormalizer.Title(journal.Publisher);
            var countryMatch = !string.IsNullOrWhiteSpace(country)
                               && !string.IsNullOrWhiteSpace(journal.Country)
                               && BibliographicNormalizer.Title(country) == BibliographicNormalizer.Title(journal.Country);
            if (publisherMatch || countryMatch)
            {
                return journal;
            }
        }

        return null;
    }

    public static Journal Create(string name, string? alternative, string? issn, string? eissn, string? publisher, string? country, string? website, DateTime now)
    {
        return new Journal
        {
            Id = Guid.NewGuid(),
            Name = Trim(name, 500),
            AlternativeName = EmptyToNull(alternative, 500),
            Issn = EmptyToNull(issn, 32),
            IssnNormalized = BibliographicNormalizer.Issn(issn),
            Eissn = EmptyToNull(eissn, 32),
            EissnNormalized = BibliographicNormalizer.Issn(eissn),
            Publisher = EmptyToNull(publisher, 300),
            Country = EmptyToNull(country, 120),
            Website = EmptyToNull(website, 2000),
            CreatedAt = now
        };
    }

    public static string? ValidateWebsite(string? website) => ScienceRules.Url(website);

    private static string Trim(string value, int max)
    {
        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }

    private static string? EmptyToNull(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }
}
