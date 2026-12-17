using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using SmartUniversity.Science.Api.Services.Reports;

namespace SmartUniversity.Science.Tests;

public class SampleFilesTests
{
    [Fact]
    public void Sample_reports_are_produced_by_the_builders()
    {
        var root = FindRoot();
        var reports = Path.Combine(root, "samples", "reports");
        Directory.CreateDirectory(reports);
        WriteImport(Path.Combine(root, "samples", "publications-import.json"));
        WriteDemo(Path.Combine(root, "samples", "publications-demo.json"));

        var font = Path.Combine(root, "src", "SmartUniversity.Science.Api", "Fonts", "OpenSans-Regular.ttf");
        ScienceFonts.EnsureFile(font);

        var rows = Rows();
        var list = Model("Список научных трудов", rows, table: false);
        var table = Model("Список научных трудов", rows, table: true);
        var annual = Model("Годовой научный отчёт", rows.Where(row => row.Year == 2026).ToList(), table: false);
        annual.HeaderLines.Insert(0, "Отчётный год: 2026");
        annual.SummaryLines.Add("Локальный индекс Хирша по eLIBRARY: 3. Это не официальный показатель.");

        var docx = DocxReportBuilder.Build(list);
        var tableDocx = DocxReportBuilder.Build(table);
        var annualDocx = DocxReportBuilder.Build(annual);
        var xlsx = XlsxReportBuilder.Build(list);
        var pdf = PdfReportBuilder.Build(table);

        File.WriteAllBytes(Path.Combine(reports, "bibliography-list.docx"), docx);
        File.WriteAllBytes(Path.Combine(reports, "bibliography-table.docx"), tableDocx);
        File.WriteAllBytes(Path.Combine(reports, "annual.docx"), annualDocx);
        File.WriteAllBytes(Path.Combine(reports, "bibliography.xlsx"), xlsx);
        File.WriteAllBytes(Path.Combine(reports, "bibliography.pdf"), pdf);

        using (var document = WordprocessingDocument.Open(new MemoryStream(docx), false))
        {
            Assert.Contains("Иванов И. И.", document.MainDocumentPart!.Document.Body!.InnerText);
        }

        using (var workbook = new XLWorkbook(new MemoryStream(xlsx)))
        {
            Assert.NotNull(workbook.Worksheet("Публикации").AutoFilter);
            Assert.Equal("Статистика", workbook.Worksheet(2).Name);
        }

        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf[..4]));
        Assert.True(PdfReportBuilder.PageCount(pdf) >= 2);
        Assert.Contains("\"schemaVersion\": \"1.0\"", File.ReadAllText(Path.Combine(root, "samples", "publications-import.json")));
        Assert.True(File.ReadAllText(Path.Combine(root, "samples", "publications-demo.json")).Split("\"externalId\"").Length - 1 >= 50);
    }

    private static ReportModel Model(string title, List<ReportRow> rows, bool table)
    {
        return new ReportModel
        {
            DocumentTitle = title,
            HeaderLines = ["Приднестровский государственный университет им. Т. Г. Шевченко", "Кафедра информатики", "Иванов Иван Иванович", "Период: 2024–2026"],
            SummaryLines = ["Источник цитирования: eLIBRARY. Неизвестные значения не заменялись нулём."],
            UseTable = table,
            Paragraphs = rows.Select(row => row.Number + ". " + row.Bibliography).ToList(),
            Rows = rows,
            Statistics =
            [
                ("Всего", rows.Count.ToString()),
                ("Индекс Хирша", "3"),
                ("Источник", "eLIBRARY")
            ],
            Total = rows.Count
        };
    }

    private static List<ReportRow> Rows()
    {
        var rows = new List<ReportRow>();
        for (var index = 1; index <= 28; index++)
        {
            var title = "Название научной работы номер " + index + " " + new string('ы', 40);
            rows.Add(new ReportRow
            {
                Number = index,
                Title = title,
                TypeName = index % 4 == 0 ? "Монография" : "Научная статья",
                Output = "Вестник науки. — " + (2000 + index) + ". — № 1. — С. 1–12.",
                Volume = index % 4 == 0 ? "10 п.л." : "0,5 п.л.",
                Coauthors = index % 2 == 0 ? "Петров П. П." : "",
                Bibliography = "Иванов И. И. " + title + " / И. И. Иванов // Вестник науки. — " + (2000 + index) + ". — № 1. — С. 1–12.",
                Authors = "Иванов И. И.",
                Year = index > 20 ? 2026 : 2000 + index,
                Doi = "10.1000/sample-" + index,
                Citations = index % 5 == 0 ? null : index,
                CitationSource = "eLIBRARY",
                Indexing = "РИНЦ"
            });
        }

        return rows;
    }

    private static void WriteImport(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """
        {
          "schemaVersion": "1.0",
          "importBatchId": "elibrary-import-001",
          "source": "eLibrary",
          "teacherId": null,
          "importedAt": "2026-12-17T08:00:00Z",
          "publications": [
            {
              "externalId": "elib-1001",
              "title": "Название научной статьи",
              "year": 2026,
              "publicationType": "Article",
              "journal": "Название журнала",
              "issue": "3",
              "pagesFrom": "25",
              "pagesTo": "32",
              "doi": null,
              "edn": "ABCDEF",
              "language": "ru",
              "citationCount": 4,
              "authors": [
                { "fullName": "Иванов Иван Иванович", "authorOrder": 1 },
                { "fullName": "Петров Пётр Петрович", "authorOrder": 2 }
              ],
              "indexing": [ { "type": "RINC", "status": "Confirmed" } ],
              "url": null
            },
            {
              "externalId": "elib-1002",
              "title": "Название монографии",
              "year": 2026,
              "publicationType": "Monograph",
              "city": "Тирасполь",
              "publisher": "Издательство",
              "pageCount": 180,
              "doi": "https://doi.org/10.1000/monograph",
              "citationCount": null,
              "authors": [ { "fullName": "Иванов Иван Иванович", "authorOrder": 1 } ],
              "indexing": [],
              "url": null
            }
          ]
        }
        """);
    }

    private static void WriteDemo(string path)
    {
        var types = new[] { "Article", "CollectionArticle", "Conference", "Abstract", "Monograph", "MonographChapter", "Textbook", "StudyGuide", "MethodicalGuide", "Patent", "Dissertation", "Preprint", "Other" };
        var items = new List<string>();
        for (var index = 1; index <= 55; index++)
        {
            var citation = index % 3 == 0 ? "null" : (index % 7).ToString();
            var doi = index % 4 == 0 ? "\"10.9700/demo/" + index + "\"" : "null";
            items.Add($$"""
                {
                  "externalId": "demo-{{index}}",
                  "title": "Демонстрационная работа {{index}}",
                  "year": {{2000 + (index % 25)}},
                  "publicationType": "{{types[index % types.Length]}}",
                  "journal": "Вестник демонстрации",
                  "doi": {{doi}},
                  "citationCount": {{citation}},
                  "authors": [ { "fullName": "Иванов Иван Иванович", "authorOrder": 1 } ],
                  "indexing": [ { "type": "RINC", "status": "Confirmed" } ]
                }
                """);
        }

        File.WriteAllText(path, "{\n  \"schemaVersion\": \"1.0\",\n  \"importBatchId\": \"demo-science-55\",\n  \"source\": \"eLibrary\",\n  \"teacherId\": null,\n  \"publications\": [\n" + string.Join(",\n", items) + "\n  ]\n}\n");
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SmartUniversity.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Не найден корень решения.");
    }
}
