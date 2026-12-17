using SmartUniversity.Science.Api.Configuration;

namespace SmartUniversity.Science.Api.Services.Publications;

public sealed class AuthorLine
{
    public string Heading { get; init; } = "";
    public string Responsibility { get; init; } = "";
}

public sealed class BibliographyWork
{
    public string TypeCode { get; init; } = "Other";
    public string Title { get; init; } = "";
    public List<AuthorLine> Authors { get; init; } = [];
    public string? Journal { get; init; }
    public string? Publisher { get; init; }
    public string? City { get; init; }
    public int? Year { get; init; }
    public string? Volume { get; init; }
    public string? Issue { get; init; }
    public string? PagesFrom { get; init; }
    public string? PagesTo { get; init; }
    public int? PageCount { get; init; }
    public string? Isbn { get; init; }
    public string? Doi { get; init; }
}

public static class BibliographyFormatter
{
    public static string Format(BibliographyWork work, BibliographyRules? rules = null)
    {
        rules ??= new BibliographyRules();
        return work.TypeCode switch
        {
            "Article" or "CollectionArticle" => Article(work, rules),
            "Conference" or "Abstract" => Conference(work, rules),
            "Monograph" or "MonographChapter" or "Textbook" or "StudyGuide" or "MethodicalGuide" or "MethodicalRecommendations"
                => Book(work, rules),
            "Patent" or "SoftwareCertificate" => Patent(work, rules),
            "Dissertation" or "DissertationAbstract" => Dissertation(work, rules),
            "Preprint" => Preprint(work, rules),
            _ => Generic(work, rules)
        };
    }

    public static string Output(BibliographyWork work, BibliographyRules? rules = null)
    {
        rules ??= new BibliographyRules();
        return work.TypeCode switch
        {
            "Monograph" or "MonographChapter" or "Textbook" or "StudyGuide" or "MethodicalGuide" or "MethodicalRecommendations"
                or "Dissertation" or "DissertationAbstract" => Imprint(work, rules),
            _ => ArticleTail(work, rules, includeJournal: true)
        };
    }

    public static string Volume(BibliographyWork work)
    {
        if (work.PageCount is int count)
        {
            return count + " с.";
        }

        var pages = Pages(work);
        return pages ?? "—";
    }

    public static string Coauthors(IReadOnlyList<AuthorLine> authors)
    {
        if (authors.Count <= 1)
        {
            return "—";
        }

        var names = authors.Skip(1).Select(author => author.Responsibility).Where(name => name.Length > 0);
        var text = string.Join(", ", names);
        return text.Length == 0 ? "—" : text;
    }

    private static string Article(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        if (!string.IsNullOrWhiteSpace(work.Journal))
        {
            line += rules.AreaSeparator + work.Journal.Trim();
        }

        var tail = ArticleParts(work, includeJournal: false);
        if (tail.Count > 0)
        {
            line += rules.ElementSeparator + string.Join(rules.ElementSeparator, tail);
        }

        return Finish(line);
    }

    private static string Conference(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        if (!string.IsNullOrWhiteSpace(work.Journal))
        {
            line += rules.AreaSeparator + work.Journal.Trim();
        }

        var tail = new List<string>();
        if (!string.IsNullOrWhiteSpace(work.City) && work.Year is int year)
        {
            tail.Add(work.City.Trim() + ", " + year);
        }
        else if (!string.IsNullOrWhiteSpace(work.City))
        {
            tail.Add(work.City.Trim());
        }
        else if (work.Year is int onlyYear)
        {
            tail.Add(onlyYear.ToString());
        }

        if (Pages(work) is string pages)
        {
            tail.Add(pages);
        }

        if (tail.Count > 0)
        {
            line += rules.ElementSeparator + string.Join(rules.ElementSeparator, tail);
        }

        return Finish(line);
    }

    private static string Book(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        var imprint = Imprint(work, rules);
        if (imprint.Length > 0)
        {
            line += rules.ElementSeparator + imprint;
        }

        if (work.PageCount is int pages)
        {
            line += rules.ElementSeparator + pages + " с";
        }

        if (!string.IsNullOrWhiteSpace(work.Isbn))
        {
            line += rules.ElementSeparator + "ISBN " + work.Isbn.Trim();
        }

        return Finish(line);
    }

    private static string Patent(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        var tail = new List<string>();
        if (!string.IsNullOrWhiteSpace(work.Publisher))
        {
            tail.Add(work.Publisher.Trim());
        }

        if (work.Year is int year)
        {
            tail.Add(year.ToString());
        }

        if (!string.IsNullOrWhiteSpace(work.Isbn))
        {
            tail.Add(work.Isbn.Trim());
        }

        if (tail.Count > 0)
        {
            line += rules.ElementSeparator + string.Join(rules.ElementSeparator, tail);
        }

        return Finish(line);
    }

    private static string Dissertation(BibliographyWork work, BibliographyRules rules) => Book(work, rules);

    private static string Preprint(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        var tail = new List<string>();
        if (work.Year is int year)
        {
            tail.Add(year.ToString());
        }

        if (!string.IsNullOrWhiteSpace(work.Doi))
        {
            tail.Add("DOI " + work.Doi.Trim());
        }

        if (tail.Count > 0)
        {
            line += rules.ElementSeparator + string.Join(rules.ElementSeparator, tail);
        }

        return Finish(line);
    }

    private static string Generic(BibliographyWork work, BibliographyRules rules)
    {
        var line = Head(work, rules);
        var tail = ArticleParts(work, includeJournal: false);
        if (!string.IsNullOrWhiteSpace(work.Journal))
        {
            line += rules.AreaSeparator + work.Journal.Trim();
        }

        if (tail.Count > 0)
        {
            line += rules.ElementSeparator + string.Join(rules.ElementSeparator, tail);
        }

        return Finish(line);
    }

    private static string Head(BibliographyWork work, BibliographyRules rules)
    {
        var title = work.Title.Trim();
        var heading = work.Authors.Count > 0 ? work.Authors[0].Heading : "";
        var line = heading.Length == 0 ? title : heading + " " + title;
        var responsibility = string.Join(", ", work.Authors.Select(author => author.Responsibility).Where(name => name.Length > 0));
        if (responsibility.Length > 0)
        {
            line += rules.ResponsibilitySeparator + responsibility;
        }

        return line;
    }

    private static string ArticleTail(BibliographyWork work, BibliographyRules rules, bool includeJournal)
    {
        var parts = new List<string>();
        if (includeJournal && !string.IsNullOrWhiteSpace(work.Journal))
        {
            parts.Add(work.Journal.Trim());
        }

        parts.AddRange(ArticleParts(work, includeJournal: false));
        return string.Join(rules.ElementSeparator, parts);
    }

    private static List<string> ArticleParts(BibliographyWork work, bool includeJournal)
    {
        var tail = new List<string>();
        if (includeJournal && !string.IsNullOrWhiteSpace(work.Journal))
        {
            tail.Add(work.Journal.Trim());
        }

        if (work.Year is int year)
        {
            tail.Add(year.ToString());
        }

        if (!string.IsNullOrWhiteSpace(work.Volume))
        {
            tail.Add("Т. " + work.Volume.Trim());
        }

        if (!string.IsNullOrWhiteSpace(work.Issue))
        {
            tail.Add("№ " + work.Issue.Trim());
        }

        if (Pages(work) is string pages)
        {
            tail.Add(pages);
        }

        return tail;
    }

    private static string Imprint(BibliographyWork work, BibliographyRules rules)
    {
        string? place = null;
        if (!string.IsNullOrWhiteSpace(work.City) && !string.IsNullOrWhiteSpace(work.Publisher))
        {
            place = work.City.Trim() + rules.PublisherSeparator + work.Publisher.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(work.Publisher))
        {
            place = work.Publisher.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(work.City))
        {
            place = work.City.Trim();
        }

        if (work.Year is int year)
        {
            return place is null ? year.ToString() : place + ", " + year;
        }

        return place ?? "";
    }

    private static string? Pages(BibliographyWork work)
    {
        var from = work.PagesFrom?.Trim();
        var to = work.PagesTo?.Trim();
        if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to))
        {
            return "С. " + from + "–" + to;
        }

        if (!string.IsNullOrEmpty(from))
        {
            return "С. " + from;
        }

        if (!string.IsNullOrEmpty(to))
        {
            return "С. " + to;
        }

        return null;
    }

    private static string Finish(string line)
    {
        var text = line.Trim();
        return text.EndsWith('.') ? text : text + ".";
    }
}
