using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace SmartUniversity.Science.Api.Services.Reports;

public static class DocxReportBuilder
{
    public static byte[] Build(ReportModel model)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body());
            var body = main.Document.Body!;
            body.Append(Paragraph(model.DocumentTitle, bold: true, size: 32));
            foreach (var line in model.HeaderLines)
            {
                body.Append(Paragraph(line, bold: false, size: 24));
            }

            foreach (var line in model.SummaryLines)
            {
                body.Append(Paragraph(line, bold: false, size: 24));
            }

            if (model.UseTable)
            {
                body.Append(Table(model.Rows));
            }
            else
            {
                foreach (var line in model.Paragraphs)
                {
                    body.Append(Paragraph(line, bold: false, size: 24));
                }
            }

            body.Append(Paragraph("Всего работ: " + model.Total, bold: true, size: 24));
            body.Append(Paragraph("Дата ____________    Подпись ____________", bold: false, size: 24));
            main.Document.Save();
        }

        return stream.ToArray();
    }

    private static Paragraph Paragraph(string text, bool bold, int size)
    {
        var run = new Run();
        var properties = new RunProperties(new RunFonts { Ascii = "Times New Roman", HighAnsi = "Times New Roman", EastAsia = "Times New Roman", ComplexScript = "Times New Roman" }, new FontSize { Val = size.ToString() });
        if (bold)
        {
            properties.Append(new Bold());
        }

        run.Append(properties);
        run.Append(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new Paragraph(run);
    }

    private static Table Table(IReadOnlyList<ReportRow> rows)
    {
        var table = new Table();
        table.AppendChild(new TableProperties(new TableBorders(
            new TopBorder { Val = BorderValues.Single, Size = 4 },
            new BottomBorder { Val = BorderValues.Single, Size = 4 },
            new LeftBorder { Val = BorderValues.Single, Size = 4 },
            new RightBorder { Val = BorderValues.Single, Size = 4 },
            new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
            new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));
        table.Append(Header("№", "Наименование научного труда", "Вид работы", "Выходные данные", "Объём", "Соавторы"));
        foreach (var row in rows)
        {
            table.Append(Header(row.Number.ToString(), row.Title, row.TypeName, row.Output, row.Volume, row.Coauthors));
        }

        return table;
    }

    private static TableRow Header(params string[] cells)
    {
        var row = new TableRow();
        foreach (var cell in cells)
        {
            row.Append(new TableCell(Paragraph(cell, bold: false, size: 20)));
        }

        return row;
    }
}
