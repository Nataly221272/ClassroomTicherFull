using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Services.Authors;
using SmartUniversity.Science.Api.Services.Publications;

namespace SmartUniversity.Science.Tests;

public class AlgorithmTests
{
    [Fact]
    public void Hirsch_example_is_three()
    {
        var result = HirschIndex.Calculate([10, 8, 5, 3, 2, 0]);
        Assert.Equal(3, result.HIndex);
        Assert.True(result.IsReliable);
        Assert.False(result.IsPreliminary);
        Assert.Equal(6, result.KnownCount);
    }

    [Fact]
    public void Hirsch_ignores_unknown_and_does_not_treat_it_as_zero()
    {
        var result = HirschIndex.Calculate([10, null, 8, 5]);
        Assert.Equal(3, result.HIndex);
        Assert.True(result.IsPreliminary);
        Assert.False(result.IsReliable);
        Assert.Equal(3, result.KnownCount);
        Assert.Equal(4, result.TotalCount);
        Assert.Contains("нулём", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Hirsch_without_known_values_is_not_zero()
    {
        var result = HirschIndex.Calculate([null, null]);
        Assert.Null(result.HIndex);
        Assert.False(result.IsReliable);
        Assert.Equal(0, result.KnownCount);
    }

    [Fact]
    public void Hirsch_known_zeros_are_a_real_zero()
    {
        var result = HirschIndex.Calculate([0, 0, 0]);
        Assert.Equal(0, result.HIndex);
        Assert.True(result.IsReliable);
    }

    [Theory]
    [InlineData("https://doi.org/10.1000/ABC", "10.1000/abc")]
    [InlineData("DOI: 10.1000/XYZ", "10.1000/xyz")]
    [InlineData(" 10.1000 / ABC ", "10.1000/abc")]
    public void Doi_normalization_strips_prefix_and_spaces(string raw, string expected)
        => Assert.Equal(expected, BibliographicNormalizer.Doi(raw));

    [Fact]
    public void Title_normalization_ignores_case_quotes_and_line_breaks()
    {
        var left = BibliographicNormalizer.Title("«Научная\nработа»");
        var right = BibliographicNormalizer.Title("Научная   работа");
        Assert.Equal(left, right);
        Assert.DoesNotContain("«", left);
    }

    [Fact]
    public void Authors_are_not_merged_by_surname_and_initials()
    {
        var full = AuthorService.Create(new AuthorInput { FullName = "Иванов Иван Иванович" });
        Assert.Null(AuthorService.Find([full], new AuthorInput { FullName = "Иванов И. И." }));
        Assert.Equal(full.Id, AuthorService.Find([full], new AuthorInput { FullName = "Иванов Иван Иванович" })!.Id);
    }

    [Fact]
    public void Journals_are_not_merged_by_name_alone()
    {
        var journal = JournalService.Create("Вестник науки", null, null, null, "Университет", "Молдова", null, DateTime.UtcNow);
        Assert.Null(JournalService.Find([journal], "Вестник науки", null, null, null, null));
        Assert.NotNull(JournalService.Find([journal], "Другое название", "1234-5678", null, null, null) is null
            ? JournalService.Find([journal], "Вестник науки", null, null, "Университет", null)
            : null);
        var byPublisher = JournalService.Find([journal], "Вестник науки", null, null, "Университет", null);
        Assert.Equal(journal.Id, byPublisher!.Id);
    }

    [Fact]
    public void Duplicate_matches_doi_then_edn_then_description()
    {
        var first = Record(Guid.NewGuid(), "10.1000/abc", null, "другая работа", 2020, "иванов иван", "j:вестник");
        var second = Record(Guid.NewGuid(), null, "ABCDEF", "ещё работа", 2021, "петров пётр", "j:сборник");
        var doi = DuplicateMatcher.Find(Query(doi: "10.1000/abc"), [first, second]);
        Assert.Equal(DuplicateOutcome.Existing, doi.Outcome);
        Assert.Equal(first.Id, doi.PublicationId);

        var edn = DuplicateMatcher.Find(Query(edn: "abcdef"), [first, second]);
        Assert.Equal(DuplicateOutcome.Existing, edn.Outcome);
        Assert.Equal(second.Id, edn.PublicationId);

        var described = DuplicateMatcher.Find(Query(title: "Другая работа!", year: 2020, authors: "Иванов Иван", edition: "j:вестник"), [first, second]);
        Assert.Equal(DuplicateOutcome.Existing, described.Outcome);
        Assert.Equal(first.Id, described.PublicationId);
    }

    [Fact]
    public void Conflicting_identifiers_are_not_merged()
    {
        var byDoi = Record(Guid.NewGuid(), "10.1000/left", "AAAAAA", "работа", 2024, "иванов иван", "j:вестник");
        var byEdn = Record(Guid.NewGuid(), "10.1000/right", "BBBBBB", "работа", 2024, "иванов иван", "j:вестник");
        var match = DuplicateMatcher.Find(Query(doi: "10.1000/left", edn: "BBBBBB"), [byDoi, byEdn]);
        Assert.Equal(DuplicateOutcome.Conflict, match.Outcome);
        Assert.Contains(byDoi.Id, match.RelatedIds);
        Assert.Contains(byEdn.Id, match.RelatedIds);
    }

    [Fact]
    public void Same_title_and_year_with_other_authors_is_only_possible()
    {
        var existing = Record(Guid.NewGuid(), null, null, "методы обучения", 2024, "иванов иван", "j:вестник");
        var match = DuplicateMatcher.Find(Query(title: "Методы обучения", year: 2024, authors: "Петров Пётр", edition: "j:вестник"), [existing]);
        Assert.Equal(DuplicateOutcome.Possible, match.Outcome);
    }

    [Fact]
    public void External_id_matches_inside_one_source()
    {
        var existing = new DuplicateRecord(Guid.NewGuid(), null, null, "работа", 2024, "иванов", "j:вестник", [new SourceKey("eLibrary", "publication-001")]);
        var match = DuplicateMatcher.Find(new DuplicateQuery(null, null, "другое", 1999, "", "", "eLibrary", "publication-001"), [existing]);
        Assert.Equal(DuplicateOutcome.Existing, match.Outcome);
        var otherSource = DuplicateMatcher.Find(new DuplicateQuery(null, null, "другое", 1999, "", "", "Crossref", "publication-001"), [existing]);
        Assert.Equal(DuplicateOutcome.New, otherSource.Outcome);
    }

    [Fact]
    public void Article_and_monograph_match_the_examples()
    {
        var article = new BibliographyWork
        {
            TypeCode = "Article",
            Title = "Название научной статьи",
            Journal = "Название журнала",
            Year = 2026,
            Issue = "3",
            PagesFrom = "25",
            PagesTo = "32",
            Authors =
            [
                new AuthorLine { Heading = "Иванов И. И.", Responsibility = "И. И. Иванов" },
                new AuthorLine { Heading = "Петров П. П.", Responsibility = "П. П. Петров" }
            ]
        };
        Assert.Equal(
            "Иванов И. И. Название научной статьи / И. И. Иванов, П. П. Петров // Название журнала. — 2026. — № 3. — С. 25–32.",
            BibliographyFormatter.Format(article));

        var monograph = new BibliographyWork
        {
            TypeCode = "Monograph",
            Title = "Название монографии",
            City = "Тирасполь",
            Publisher = "Издательство",
            Year = 2026,
            PageCount = 180,
            Authors = [new AuthorLine { Heading = "Иванов И. И.", Responsibility = "И. И. Иванов" }]
        };
        Assert.Equal(
            "Иванов И. И. Название монографии / И. И. Иванов. — Тирасполь : Издательство, 2026. — 180 с.",
            BibliographyFormatter.Format(monograph));
    }

    [Fact]
    public void Missing_requisites_are_not_invented()
    {
        var text = BibliographyFormatter.Format(new BibliographyWork { TypeCode = "Article", Title = "Без выходных данных" });
        Assert.DoesNotContain("№", text);
        Assert.DoesNotContain("С.", text);
        Assert.Equal("Без выходных данных.", text);
    }

    private static DuplicateRecord Record(Guid id, string? doi, string? edn, string title, int year, string authors, string edition)
        => new(id, doi, edn, title, year, authors, edition, []);

    private static DuplicateQuery Query(string? doi = null, string? edn = null, string? title = null, int? year = null, string? authors = null, string? edition = null)
        => new(BibliographicNormalizer.Doi(doi), BibliographicNormalizer.Edn(edn), BibliographicNormalizer.Title(title), year, BibliographicNormalizer.Person(authors), edition ?? "", null, null);
}
