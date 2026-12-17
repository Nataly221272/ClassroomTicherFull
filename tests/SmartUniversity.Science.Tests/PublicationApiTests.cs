using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmartUniversity.Science.Api.DTOs;

namespace SmartUniversity.Science.Tests;

public class PublicationApiTests : IClassFixture<ScienceApiFactory>
{
    private readonly ScienceApiFactory _factory;

    public PublicationApiTests(ScienceApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_is_public()
    {
        var client = TestTokens.Client(_factory, null);
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Creates_article_monograph_and_study_guide_with_author_order()
    {
        var teacher = "pub-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var article = await Create(client, "Article", "Статья о тестировании " + teacher, 2024, authors: ["Петров Пётр Петрович", "Иванов Иван Иванович"], journal: "Вестник тестов", issue: "2", pagesFrom: "10", pagesTo: "12");
        Assert.Equal("Article", article.TypeCode);
        Assert.Equal(2, article.Authors.Count);
        Assert.Equal("Петров П. П.", article.Authors[0].ShortName);

        article = await TestJson.Read<PublicationDetailsDto>(await client.PutAsJsonAsync("/api/publications/" + article.Id, new
        {
            title = article.Title,
            publicationType = "Article",
            year = 2024,
            journal = "Вестник тестов",
            issue = "2",
            pagesFrom = "10",
            pagesTo = "12",
            authors = new[]
            {
                new { fullName = "Иванов Иван Иванович", authorOrder = 1 },
                new { fullName = "Петров Пётр Петрович", authorOrder = 2 }
            }
        }));
        Assert.Equal("Иванов И. И.", article.Authors[0].ShortName);
        Assert.Equal("Петров П. П.", article.Authors[1].ShortName);

        var monograph = await Create(client, "Monograph", "Монография " + teacher, 2023, authors: ["Иванов Иван Иванович"], city: "Тирасполь", publisher: "Издательство", pageCount: 180);
        Assert.Equal("Monograph", monograph.TypeCode);
        Assert.Contains("180 с.", monograph.Bibliography);

        var guide = await Create(client, "StudyGuide", "Пособие " + teacher, 2022, authors: ["Иванов Иван Иванович"], city: "Тирасполь", publisher: "Издательство", pageCount: 90);
        Assert.Equal("StudyGuide", guide.TypeCode);

        var list = await TestJson.Read<PublicationPageDto>(await client.GetAsync("/api/publications?search=" + Uri.EscapeDataString(teacher)));
        Assert.Equal(3, list.Total);
        Assert.Equal(2024, list.Items[0].Year);

        var byYear = await TestJson.Read<PublicationPageDto>(await client.GetAsync("/api/publications?year=2023&search=" + Uri.EscapeDataString(teacher)));
        Assert.Single(byYear.Items);
        var byType = await TestJson.Read<PublicationPageDto>(await client.GetAsync("/api/publications?type=StudyGuide&search=" + Uri.EscapeDataString(teacher)));
        Assert.Single(byType.Items);
    }

    [Fact]
    public async Task Exact_doi_is_not_created_twice_and_other_teacher_cannot_read_the_list()
    {
        var owner = "owner-" + Guid.NewGuid().ToString("N");
        var other = "other-" + Guid.NewGuid().ToString("N");
        var doi = "10.9000/" + Guid.NewGuid().ToString("N");
        var ownerClient = TestTokens.Client(_factory, owner);
        var created = await Create(ownerClient, "Article", "Уникальная статья " + doi, 2025, authors: ["Иванов Иван Иванович"], doi: doi, journal: "Журнал");
        var duplicate = await ownerClient.PostAsJsonAsync("/api/publications", Body("Article", "Другое название", 2025, ["Иванов Иван Иванович"], doi: doi));
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var otherClient = TestTokens.Client(_factory, other);
        var foreign = await otherClient.GetAsync("/api/publications/" + created.Id);
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        var foreignList = await TestJson.Read<PublicationPageDto>(await otherClient.GetAsync("/api/publications?search=" + Uri.EscapeDataString(doi)));
        Assert.Empty(foreignList.Items);

        var linked = await TestJson.Read<PublicationDetailsDto>(await otherClient.PostAsync("/api/publications/" + created.Id + "/link", null));
        Assert.Equal(created.Id, linked.Id);
        var ownerList = await TestJson.Read<PublicationPageDto>(await ownerClient.GetAsync("/api/publications?search=" + Uri.EscapeDataString(doi)));
        Assert.Single(ownerList.Items);
    }

    [Fact]
    public async Task Shared_publication_cannot_be_edited_by_a_teacher_and_removal_is_personal()
    {
        var first = "share-a-" + Guid.NewGuid().ToString("N");
        var second = "share-b-" + Guid.NewGuid().ToString("N");
        var doi = "10.9100/" + Guid.NewGuid().ToString("N");
        var firstClient = TestTokens.Client(_factory, first);
        var created = await Create(firstClient, "Article", "Общая статья " + doi, 2021, authors: ["Иванов Иван Иванович", "Петров Пётр Петрович"], doi: doi, journal: "Общий журнал");
        var secondClient = TestTokens.Client(_factory, second);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.PostAsync("/api/publications/" + created.Id + "/link", null)).StatusCode);

        var forbidden = await firstClient.PutAsJsonAsync("/api/publications/" + created.Id, Body("Article", "Чужое название", 2021, ["Иванов Иван Иванович"], doi: doi, journal: "Общий журнал"));
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var still = await TestJson.Read<PublicationDetailsDto>(await secondClient.GetAsync("/api/publications/" + created.Id));
        Assert.Equal(created.Title, still.Title);

        Assert.Equal(HttpStatusCode.NoContent, (await firstClient.DeleteAsync("/api/publications/" + created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await firstClient.GetAsync("/api/publications/" + created.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.GetAsync("/api/publications/" + created.Id)).StatusCode);
    }

    private static async Task<PublicationDetailsDto> Create(HttpClient client, string type, string title, int year, string[] authors, string? doi = null, string? journal = null, string? issue = null, string? pagesFrom = null, string? pagesTo = null, string? city = null, string? publisher = null, int? pageCount = null)
    {
        var response = await client.PostAsJsonAsync("/api/publications", Body(type, title, year, authors, doi, journal, issue, pagesFrom, pagesTo, city, publisher, pageCount));
        return await TestJson.Read<PublicationDetailsDto>(response);
    }

    private static object Body(string type, string title, int year, string[] authors, string? doi = null, string? journal = null, string? issue = null, string? pagesFrom = null, string? pagesTo = null, string? city = null, string? publisher = null, int? pageCount = null)
        => new
        {
            title,
            publicationType = type,
            year,
            doi,
            journal,
            issue,
            pagesFrom,
            pagesTo,
            city,
            publisher,
            pageCount,
            authors = authors.Select((name, index) => new { fullName = name, authorOrder = index + 1 }).ToArray()
        };
}
