using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartUniversity.Science.Api.Services.Publications;

public static partial class BibliographicNormalizer
{
    public static string? Doi(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = Whitespace().Replace(value.Trim(), "");
        var lower = text.ToLowerInvariant();
        string[] prefixes =
        [
            "https://doi.org/",
            "http://doi.org/",
            "https://dx.doi.org/",
            "http://dx.doi.org/",
            "doi.org/",
            "doi:"
        ];
        foreach (var prefix in prefixes)
        {
            if (lower.StartsWith(prefix, StringComparison.Ordinal))
            {
                lower = lower[prefix.Length..];
                break;
            }
        }

        lower = lower.Trim().Trim('/');
        return lower.Length == 0 ? null : lower;
    }

    public static string? Edn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = Whitespace().Replace(value.Trim(), "").ToUpperInvariant();
        return text.Length == 0 ? null : text;
    }

    public static string? Issn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim().Replace("-", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal).ToUpperInvariant();
        return text.Length == 0 ? null : text;
    }

    public static string? Orcid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(ch => char.IsDigit(ch) || ch == 'X' || ch == 'x').ToArray()).ToUpperInvariant();
        if (digits.Length != 16)
        {
            return null;
        }

        return string.Create(19, digits, static (span, source) =>
        {
            source.AsSpan(0, 4).CopyTo(span);
            span[4] = '-';
            source.AsSpan(4, 4).CopyTo(span[5..]);
            span[9] = '-';
            source.AsSpan(8, 4).CopyTo(span[10..]);
            span[14] = '-';
            source.AsSpan(12, 4).CopyTo(span[15..]);
        });
    }

    public static string Title(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var text = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        text = text.Replace('ё', 'е').Replace('Ё', 'Е');
        foreach (var quote in new[] { '«', '»', '“', '”', '„', '"', '\'', '’', '«', '»' })
        {
            text = text.Replace(quote, ' ');
        }

        foreach (var mark in new[] { '.', ',', ';', ':', '!', '?', '—', '–', '-', '(', ')', '[', ']', '{', '}', '/' })
        {
            text = text.Replace(mark, ' ');
        }

        return Collapse(text).ToLowerInvariant();
    }

    public static string Person(string? value) => Title(value);

    public static string AuthorsKey(IEnumerable<string?> names)
    {
        var parts = names
            .Select(Person)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal);
        return string.Join('|', parts);
    }

    public static string Edition(string? journal, string? publisher, string? city)
    {
        var journalKey = Title(journal);
        if (journalKey.Length > 0)
        {
            return "j:" + journalKey;
        }

        var publisherKey = Title(publisher);
        var cityKey = Title(city);
        if (publisherKey.Length == 0 && cityKey.Length == 0)
        {
            return "";
        }

        return "p:" + publisherKey + "/" + cityKey;
    }

    public static double Jaccard(string left, string right)
    {
        var a = left.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var b = right.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var intersection = a.Count(token => b.Contains(token));
        var union = a.Count + b.Count - intersection;
        return union == 0 ? 0 : (double)intersection / union;
    }

    public static string Collapse(string value)
    {
        var builder = new StringBuilder(value.Length);
        var space = false;
        foreach (var ch in value.Trim())
        {
            if (char.IsWhiteSpace(ch))
            {
                space = builder.Length > 0;
                continue;
            }

            if (space)
            {
                builder.Append(' ');
                space = false;
            }

            builder.Append(ch);
        }

        return builder.ToString();
    }

    public static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = Collapse(value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' '));
        if (text.Length == 0)
        {
            return null;
        }

        return text.Length <= max ? text : text[..max];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

public readonly record struct PersonName(string LastName, string? FirstName, string? MiddleName, string FullName, string ShortName, string Responsibility, bool InitialsOnly)
{
    public static PersonName Parse(string? fullName, string? lastName, string? firstName, string? middleName, string? shortName)
    {
        var full = BibliographicNormalizer.Collapse(fullName ?? "");
        var last = BibliographicNormalizer.Collapse(lastName ?? "");
        var first = BibliographicNormalizer.Collapse(firstName ?? "");
        var middle = BibliographicNormalizer.Collapse(middleName ?? "");
        if (last.Length == 0 && full.Length > 0)
        {
            var parts = full.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            last = parts[0];
            if (parts.Length > 1 && first.Length == 0)
            {
                first = parts[1];
            }

            if (parts.Length > 2 && middle.Length == 0)
            {
                middle = string.Join(' ', parts.Skip(2));
            }
        }

        if (full.Length == 0)
        {
            full = string.Join(' ', new[] { last, first, middle }.Where(x => x.Length > 0));
        }

        var initialsOnly = IsInitial(first) || (first.Length == 0 && IsInitial(middle));
        var heading = BibliographicNormalizer.Collapse(shortName ?? "");
        if (heading.Length == 0)
        {
            heading = BuildHeading(last, first, middle);
        }

        var responsibility = BuildResponsibility(last, first, middle);
        return new PersonName(last, NullIfEmpty(first), NullIfEmpty(middle), full, heading, responsibility, initialsOnly && !HasGivenName(first, middle));
    }

    public static bool IsInitial(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim().TrimEnd('.');
        return text.Length == 1;
    }

    private static bool HasGivenName(string first, string middle)
        => (!string.IsNullOrWhiteSpace(first) && !IsInitial(first)) || (!string.IsNullOrWhiteSpace(middle) && !IsInitial(middle));

    public static string Initial(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "";
        }

        var text = name.Trim();
        if (text.EndsWith('.'))
        {
            text = text.TrimEnd('.');
        }

        if (text.Length == 0)
        {
            return "";
        }

        return char.ToUpper(text[0], CultureInfo.GetCultureInfo("ru-RU")).ToString() + ".";
    }

    private static string BuildHeading(string last, string first, string middle)
    {
        var initials = JoinInitials(first, middle);
        if (last.Length == 0)
        {
            return initials;
        }

        return initials.Length == 0 ? last : last + " " + initials;
    }

    private static string BuildResponsibility(string last, string first, string middle)
    {
        var initials = JoinInitials(first, middle);
        if (last.Length == 0)
        {
            return initials;
        }

        return initials.Length == 0 ? last : initials + " " + last;
    }

    private static string JoinInitials(string first, string middle)
    {
        var parts = new[] { Initial(first), Initial(middle) }.Where(x => x.Length > 0);
        return string.Join(' ', parts);
    }

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;
}
