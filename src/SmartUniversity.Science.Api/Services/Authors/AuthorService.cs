using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Models;
using SmartUniversity.Science.Api.Services.Publications;
using SmartUniversity.Science.Api.Services.Validation;

namespace SmartUniversity.Science.Api.Services.Authors;

public sealed class AuthorService
{
    public static Author? Find(IEnumerable<Author> authors, AuthorInput input)
    {
        var person = PersonName.Parse(input.FullName, input.LastName, input.FirstName, input.MiddleName, input.ShortName);
        var orcid = BibliographicNormalizer.Orcid(input.Orcid);
        if (input.Id is Guid id)
        {
            var byId = authors.FirstOrDefault(author => author.Id == id);
            if (byId is not null)
            {
                return byId;
            }
        }

        return Find(authors, person, orcid, Clean(input.ElibraryAuthorId), Clean(input.SpinCode));
    }

    public static Author? Find(IEnumerable<Author> authors, PersonName person, string? orcid, string? elibraryId, string? spin)
    {
        if (!string.IsNullOrEmpty(orcid))
        {
            var match = authors.FirstOrDefault(author => author.Orcid == orcid);
            if (match is not null)
            {
                return match;
            }
        }

        if (!string.IsNullOrEmpty(elibraryId))
        {
            var match = authors.FirstOrDefault(author => string.Equals(author.ElibraryAuthorId, elibraryId, StringComparison.Ordinal));
            if (match is not null)
            {
                return match;
            }
        }

        if (!string.IsNullOrEmpty(spin))
        {
            var match = authors.FirstOrDefault(author => string.Equals(author.SpinCode, spin, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                return match;
            }
        }

        if (person.InitialsOnly || PersonName.IsInitial(person.FirstName) || string.IsNullOrWhiteSpace(person.FirstName))
        {
            return null;
        }

        var key = BibliographicNormalizer.Person(person.FullName);
        if (key.Length == 0)
        {
            return null;
        }

        return authors.FirstOrDefault(author =>
        {
            var other = PersonName.Parse(author.FullName, author.LastName, author.FirstName, author.MiddleName, author.ShortName);
            return !other.InitialsOnly
                   && !PersonName.IsInitial(other.FirstName)
                   && BibliographicNormalizer.Person(author.FullName) == key;
        });
    }

    public static Author Create(AuthorInput input)
    {
        var person = PersonName.Parse(input.FullName, input.LastName, input.FirstName, input.MiddleName, input.ShortName);
        return Create(person, BibliographicNormalizer.Orcid(input.Orcid), Clean(input.ElibraryAuthorId), Clean(input.SpinCode), input.AlternativeName, input.Affiliation);
    }

    public static Author Create(PersonName person, string? orcid, string? elibraryId, string? spin, string? alternative, string? affiliation)
    {
        var last = person.LastName.Length == 0 ? person.FullName : person.LastName;
        return new Author
        {
            Id = Guid.NewGuid(),
            LastName = Cut(last, 150),
            FirstName = CutOrNull(person.FirstName, 150),
            MiddleName = CutOrNull(person.MiddleName, 150),
            FullName = Cut(person.FullName.Length == 0 ? last : person.FullName, 400),
            ShortName = Cut(person.ShortName.Length == 0 ? last : person.ShortName, 200),
            AlternativeName = CutOrNull(alternative, 400),
            Orcid = orcid,
            ElibraryAuthorId = CutOrNull(elibraryId, 64),
            SpinCode = CutOrNull(spin, 32),
            Affiliation = CutOrNull(affiliation, 500)
        };
    }

    public static string? Validate(IReadOnlyList<AuthorInput>? authors)
    {
        if (authors is null)
        {
            return null;
        }

        if (authors.Count > ScienceRules.AuthorsMax)
        {
            return $"В публикации не больше {ScienceRules.AuthorsMax} авторов.";
        }

        foreach (var author in authors)
        {
            var person = PersonName.Parse(author.FullName, author.LastName, author.FirstName, author.MiddleName, author.ShortName);
            if (person.FullName.Length == 0 && person.LastName.Length == 0)
            {
                return "У автора не заполнено имя.";
            }

            if (!ScienceRules.IsSafeText(person.FullName, 400))
            {
                return "Имя автора слишком длинное или содержит недопустимые символы.";
            }
        }

        return null;
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Cut(string value, int max)
        => value.Length <= max ? value : value[..max];

    private static string? CutOrNull(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }
}
