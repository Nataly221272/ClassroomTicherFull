using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace SmartUniversity.DocumentImport.Api.Services.DocumentReaders;

public sealed class DocxDocumentReader : IDocumentReader
{
    public string Format => "docx";

    public DocumentContent Read(string path, int maxPages)
    {
        try
        {
            using var document = WordprocessingDocument.Open(path, false);
            var body = document.MainDocumentPart?.Document?.Body
                ?? throw new DocumentReadException("В DOCX нет основного текста.");
            var page = new DocumentPage { Number = 1 };
            foreach (var element in body.Elements())
            {
                if (element is Paragraph paragraph)
                {
                    var text = ParagraphText(paragraph);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        page.Blocks.Add(new TextBlock { Text = text, PageNumber = 1 });
                    }
                }
                else if (element is Table table)
                {
                    page.Tables.Add(ReadTable(table, 1));
                }
            }

            return new DocumentContent { Pages = { page } };
        }
        catch (DocumentReadException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DocumentReadException("Файл DOCX повреждён или не является документом Word. " + ex.Message);
        }
    }

    private static DocumentTable ReadTable(Table table, int pageNumber)
    {
        var result = new DocumentTable { PageNumber = pageNumber };
        var origin = new Dictionary<int, string>();
        var rowIndex = 0;
        foreach (var tr in table.Elements<TableRow>())
        {
            var row = new DocumentRow { Index = rowIndex };
            var column = 0;
            foreach (var cell in tr.Elements<TableCell>())
            {
                var span = cell.TableCellProperties?.GridSpan?.Val?.Value ?? 1;
                if (span < 1)
                {
                    span = 1;
                }

                var merge = cell.TableCellProperties?.VerticalMerge;
                var continued = merge is not null && merge.Val?.Value != MergedCellValues.Restart;
                var text = continued
                    ? origin.GetValueOrDefault(column, string.Empty)
                    : CellText(cell);
                if (!continued)
                {
                    for (var i = 0; i < span; i++)
                    {
                        origin[column + i] = text;
                    }
                }

                for (var i = 0; i < span; i++)
                {
                    row.Cells.Add(new DocumentCell
                    {
                        Column = column + i,
                        Text = i == 0 ? text : string.Empty,
                        HorizontalContinuation = i > 0,
                        VerticalContinuation = continued && i == 0
                    });
                }

                foreach (var nested in cell.Elements<Table>())
                {
                    result.Rows.AddRange(ReadTable(nested, pageNumber).Rows);
                }

                column += span;
            }

            result.Rows.Add(row);
            rowIndex++;
        }

        return result;
    }

    private static string CellText(TableCell cell)
    {
        var lines = cell.Elements<Paragraph>().Select(ParagraphText).Where(x => x.Length > 0);
        return string.Join("\n", lines).Trim();
    }

    private static string ParagraphText(Paragraph paragraph)
    {
        var builder = new StringBuilder();
        foreach (var node in paragraph.Descendants())
        {
            if (node is Text text)
            {
                builder.Append(text.Text);
            }
            else if (node is Break or CarriageReturn)
            {
                builder.Append('\n');
            }
        }

        return builder.ToString().Trim();
    }
}

public interface IDocumentReader
{
    string Format { get; }

    DocumentContent Read(string path, int maxPages);
}
