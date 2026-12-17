using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using SmartUniversity.Science.Api.DTOs;
using SmartUniversity.Science.Api.Services.Reports;

namespace SmartUniversity.Science.Tests;

public class ImportAndReportTests : IClassFixture<ScienceApiFactory>
{
    private readonly ScienceApiFactory _factory;

    public ImportAndReportTests(ScienceApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Import_is_idempotent_preserves_manual_edits_and_keeps_null_citations()
    {
        var teacher = "import-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var externalId = "ext-" + Guid.NewGuid().ToString("N");
        var doi = "10.9200/" + Guid.NewGuid().ToString("N");
        var first = await Import(client, teacher, "batch-" + externalId, Item(externalId, "Исходное название " + externalId, 2020, doi, volume: "1", citation: 4));
        Assert.Equal(1, first.Created);
        Assert.Equal(0, first.ErrorCount);

        var replay = await Import(client, teacher, "batch-" + externalId, Item(externalId, "Исходное название " + externalId, 2020, doi, volume: "1", citation: 4));
        Assert.Equal(1, replay.Created);
        var page = await TestJson.Read<PublicationPageDto>(await client.GetAsync("/api/publications?search=" + Uri.EscapeDataString(externalId)));
        Assert.Single(page.Items);

        var edited = await TestJson.Read<PublicationDetailsDto>(await client.PutAsJsonAsync("/api/publications/" + page.Items[0].Id, new
        {
            title = "Ручное название " + externalId,
            publicationType = "Article",
            year = 2020,
            volume = "1",
            doi,
            journal = "Журнал импорта",
            authors = new[] { new { fullName = "Иванов Иван Иванович", authorOrder = 1 } }
        }));
        Assert.StartsWith("Ручное название", edited.Title);

        var second = await Import(client, teacher, "batch-2-" + externalId, Item(externalId, "Чужое название " + externalId, 2020, doi, volume: "9", citation: null));
        Assert.Equal(1, second.Updated);
        var after = await TestJson.Read<PublicationDetailsDto>(await client.GetAsync("/api/publications/" + page.Items[0].Id));
        Assert.Equal(edited.Title, after.Title);
        Assert.Equal("9", after.Volume);
        var citations = await TestJson.Read<List<CitationDto>>(await client.GetAsync("/api/publications/" + page.Items[0].Id + "/citations"));
        Assert.DoesNotContain(citations, citation => citation.CitationCount == 0);
        Assert.Contains(citations, citation => citation.CitationCount == 4);
    }

    [Fact]
    public async Task Conflicting_identifiers_and_probable_title_go_to_review()
    {
        var teacher = "dup-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var doi = "10.9300/" + Guid.NewGuid().ToString("N");
        var edn = "EDN" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await Import(client, teacher, "left-" + teacher, Item("left-" + teacher, "Левая " + teacher, 2019, doi, edn: null, citation: 1));
        await Import(client, teacher, "right-" + teacher, Item("right-" + teacher, "Правая " + teacher, 2018, doi: null, edn: edn, citation: 2));
        var conflict = await Import(client, teacher, "conflict-" + teacher, Item("conflict-" + teacher, "Конфликт " + teacher, 2017, doi, edn: edn, citation: 3));
        Assert.Equal(1, conflict.RequiresReview);
        Assert.Equal(0, conflict.Created);

        var title = "Вероятный дубль " + teacher;
        await Import(client, teacher, "probable-a-" + teacher, Item("probable-a-" + teacher, title, 2022, doi: null, authors: ["Иванов Иван Иванович"], journal: "Сборник дублей", citation: 1));
        var probable = await Import(client, teacher, "probable-b-" + teacher, Item("probable-b-" + teacher, title, 2022, doi: null, authors: ["Сидоров Сидор Сидорович"], journal: "Сборник дублей", citation: 1));
        Assert.Equal(1, probable.RequiresReview);
        Assert.Equal(0, probable.Created);
        var pending = await TestJson.Read<List<DuplicateCandidateDto>>(await client.GetAsync("/api/publications/duplicates"));
        Assert.Contains(pending, item => item.Reason.Contains("проверк", StringComparison.OrdinalIgnoreCase) || item.MatchKind is "Possible" or "Conflict");
    }

    [Fact]
    public async Task Second_teacher_import_links_the_same_record()
    {
        var doi = "10.9400/" + Guid.NewGuid().ToString("N");
        var first = "pair-a-" + Guid.NewGuid().ToString("N");
        var second = "pair-b-" + Guid.NewGuid().ToString("N");
        var payload = Item("shared-" + doi, "Совместная " + doi, 2016, doi, authors: ["Иванов Иван Иванович", "Петров Пётр Петрович"], citation: 5);
        var firstResult = await Import(TestTokens.Client(_factory, first), first, "pair-" + first, payload);
        var secondResult = await Import(TestTokens.Client(_factory, second), second, "pair-" + second, payload);
        Assert.Equal(1, firstResult.Created);
        Assert.Equal(1, secondResult.Linked + secondResult.Updated);
        var secondClient = TestTokens.Client(_factory, second);
        var page = await TestJson.Read<PublicationPageDto>(await secondClient.GetAsync("/api/publications?search=" + Uri.EscapeDataString(doi)));
        Assert.Single(page.Items);
        var firstClient = TestTokens.Client(_factory, first);
        Assert.Equal(HttpStatusCode.NoContent, (await firstClient.DeleteAsync("/api/publications/" + page.Items[0].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await secondClient.GetAsync("/api/publications/" + page.Items[0].Id)).StatusCode);
    }

    [Fact]
    public async Task Teacher_cannot_import_into_another_list()
    {
        var teacher = "self-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var response = await client.PostAsJsonAsync("/api/publications/import", new
        {
            schemaVersion = "1.0",
            importBatchId = "foreign-" + teacher,
            source = "eLibrary",
            teacherId = "someone-else",
            publications = Array.Empty<object>()
        });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Repeated_parallel_import_does_not_duplicate_rows()
    {
        var teacher = "parallel-" + Guid.NewGuid().ToString("N");
        var batch = "parallel-batch-" + teacher;
        var item = Item("parallel-item-" + teacher, "Параллельный импорт " + teacher, 2015, "10.9500/" + Guid.NewGuid().ToString("N"), citation: 1);
        var first = TestTokens.Client(_factory, teacher);
        var second = TestTokens.Client(_factory, teacher);
        var left = Import(first, teacher, batch, item);
        var right = Import(second, teacher, batch, item);
        await Task.WhenAll(left, right);
        var page = await TestJson.Read<PublicationPageDto>(await first.GetAsync("/api/publications?search=" + Uri.EscapeDataString(teacher)));
        Assert.Single(page.Items);
    }

    [Fact]
    public async Task Hirsch_uses_one_source_and_reports_are_real_files()
    {
        var teacher = "hirsch-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var counts = new int?[] { 10, 8, 5, 3, 2, 0, null };
        var items = counts.Select((count, index) => Item(
            "h-" + teacher + "-" + index,
            "Работа " + index + " " + new string('н', 30) + " " + teacher,
            2010 + index,
            "10.9600/" + teacher + index,
            citation: count,
            type: index % 5 == 0 ? "Monograph" : index % 5 == 1 ? "StudyGuide" : index % 5 == 2 ? "Conference" : "Article")).ToArray();
        var imported = await Import(client, teacher, "hirsch-" + teacher, items);
        Assert.Equal(counts.Length, imported.Created);

        var statistics = await TestJson.Read<StatisticsDto>(await client.GetAsync("/api/science/statistics?source=eLibrary"));
        Assert.Equal(counts.Length, statistics.TotalPublications);
        Assert.Equal(3, statistics.Hirsch!.HIndex);
        Assert.True(statistics.Hirsch.IsPreliminary);
        Assert.Equal(6, statistics.Hirsch.KnownCount);
        Assert.Equal(28, statistics.CitationSum);
        Assert.Equal("Calculated", statistics.Hirsch.Origin);

        var many = Enumerable.Range(0, 40).Select(index => Item(
            "page-" + teacher + "-" + index,
            "Длинное название научной работы номер " + index + " " + teacher + " " + new string('ы', 80),
            2000 + (index % 20),
            null,
            citation: index)).ToArray();
        await Import(client, teacher, "pages-" + teacher, many);

        var pdf = await client.PostAsJsonAsync("/api/reports/bibliography/pdf", new { citationSource = "eLibrary", sort = "year" });
        var pdfBytes = await pdf.Content.ReadAsByteArrayAsync();
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdfBytes[..4]));
        Assert.True(PdfReportBuilder.PageCount(pdfBytes) >= 2);

        var docx = await client.PostAsJsonAsync("/api/reports/bibliography/docx", new { kind = "Table", teacherName = "Иванов И. И.", citationSource = "eLibrary" });
        var docxBytes = await docx.Content.ReadAsByteArrayAsync();
        Assert.Equal(HttpStatusCode.OK, docx.StatusCode);
        using (var document = WordprocessingDocument.Open(new MemoryStream(docxBytes), false))
        {
            var text = document.MainDocumentPart!.Document.Body!.InnerText;
            Assert.Contains("Иванов И. И.", text);
            Assert.Contains("Список научных трудов", text);
            Assert.Contains("Подпись", text);
        }

        var xlsx = await client.PostAsJsonAsync("/api/reports/bibliography/xlsx", new { citationSource = "eLibrary" });
        var xlsxBytes = await xlsx.Content.ReadAsByteArrayAsync();
        using (var workbook = new XLWorkbook(new MemoryStream(xlsxBytes)))
        {
            Assert.Equal(2, workbook.Worksheets.Count);
            Assert.NotNull(workbook.Worksheet("Публикации").AutoFilter);
            Assert.Equal("Название", workbook.Worksheet("Публикации").Cell(1, 2).GetString());
            Assert.True(workbook.Worksheet("Статистика").Cell(2, 1).GetString().Length > 0);
        }

        var annual = await client.PostAsJsonAsync("/api/reports/annual", new { yearFrom = 2010, format = "docx", citationSource = "eLibrary", teacherName = "Иванов И. И." });
        var annualBytes = await annual.Content.ReadAsByteArrayAsync();
        using var annualDocument = WordprocessingDocument.Open(new MemoryStream(annualBytes), false);
        var annualText = annualDocument.MainDocumentPart!.Document.Body!.InnerText;
        Assert.Contains("Годовой научный отчёт", annualText);
        Assert.Contains("2010", annualText);
        Assert.Contains("Хирш", annualText);
    }

    [Fact]
    public async Task Demo_import_accepts_at_least_fifty_mixed_publications()
    {
        var teacher = "demo-" + Guid.NewGuid().ToString("N");
        var client = TestTokens.Client(_factory, teacher);
        var types = new[] { "Article", "CollectionArticle", "Conference", "Abstract", "Monograph", "MonographChapter", "Textbook", "StudyGuide", "MethodicalGuide", "Patent", "Dissertation", "Preprint", "Other" };
        var items = Enumerable.Range(1, 55).Select(index => Item(
            "demo-" + teacher + "-" + index,
            "Демонстрационная работа " + index + " " + teacher,
            2000 + (index % 25),
            index % 4 == 0 ? "10.9700/" + teacher + "/" + index : null,
            edn: index % 4 == 1 ? "DEMO" + index.ToString("0000") : null,
            citation: index % 3 == 0 ? null : index % 7,
            type: types[index % types.Length],
            authors: index % 2 == 0 ? ["Иванов Иван Иванович", "Петров Пётр Петрович"] : ["Сидорова Анна Сергеевна"])).ToArray();
        var result = await Import(client, teacher, "demo-" + teacher, items);
        Assert.Equal(55, result.Received);
        Assert.Equal(55, result.Created + result.Updated + result.Linked + result.Skipped + result.RequiresReview + result.ErrorCount);
        Assert.Equal(0, result.ErrorCount);
        var page = await TestJson.Read<PublicationPageDto>(await client.GetAsync("/api/publications?pageSize=100&search=" + Uri.EscapeDataString(teacher)));
        Assert.True(page.Total >= 50);
    }

    private static async Task<ImportResultDto> Import(HttpClient client, string teacherId, string batchId, params ImportItem[] items)
    {
        var response = await client.PostAsJsonAsync("/api/publications/import", new
        {
            schemaVersion = "1.0",
            importBatchId = batchId,
            source = "eLibrary",
            teacherId,
            importedAt = "2026-12-17T08:00:00Z",
            publications = items.Select(item => new
            {
                externalId = item.ExternalId,
                title = item.Title,
                year = item.Year,
                publicationType = item.Type,
                journal = item.Journal,
                volume = item.Volume,
                doi = item.Doi,
                edn = item.Edn,
                citationCount = item.Citation,
                authors = item.Authors.Select((name, index) => new { fullName = name, authorOrder = index + 1 }).ToArray(),
                indexing = item.Indexing,
                url = (string?)null
            }).ToArray()
        });
        return await TestJson.Read<ImportResultDto>(response);
    }

    private static ImportItem Item(string externalId, string title, int year, string? doi, string? edn = null, string? volume = null, int? citation = 0, string type = "Article", string[]? authors = null, string journal = "Журнал импорта")
        => new(externalId, title, year, type, journal, volume, doi, edn, citation, authors ?? ["Иванов Иван Иванович"], new[] { new { type = "RINC", status = "Confirmed" } });

    private sealed record ImportItem(string ExternalId, string Title, int Year, string Type, string Journal, string? Volume, string? Doi, string? Edn, int? Citation, string[] Authors, object Indexing);
}
