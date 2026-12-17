using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace SmartUniversity.Science.Api.Services.Reports;

public static class ScienceFonts
{
    private static readonly object Gate = new();
    private static bool _ready;

    public static void Ensure(IHostEnvironment environment)
    {
        var path = Configuration.JwtKeyProvider.ResolvePath(Path.Combine("Fonts", "OpenSans-Regular.ttf"), environment);
        EnsureFile(path);
    }

    public static void EnsureFile(string path)
    {
        lock (Gate)
        {
            if (_ready || GlobalFontSettings.FontResolver is OpenSansFontResolver)
            {
                _ready = true;
                return;
            }

            if (!File.Exists(path))
            {
                throw new InvalidOperationException("Не найден шрифт Open Sans для PDF с кириллицей: " + path);
            }

            try
            {
                GlobalFontSettings.FontResolver = new OpenSansFontResolver(File.ReadAllBytes(path));
            }
            catch (InvalidOperationException)
            {
                // Резолвер уже установлен этим процессом.
            }

            _ready = true;
        }
    }
}

public sealed class OpenSansFontResolver : IFontResolver
{
    private readonly byte[] _font;

    public OpenSansFontResolver(byte[] font) => _font = font;

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        => new("OpenSans#Regular");

    public byte[]? GetFont(string faceName) => _font;
}

public static class PdfReportBuilder
{
    public static byte[] Build(ReportModel model)
    {
        var document = new PdfDocument();
        document.Info.Title = model.DocumentTitle;
        var font = new XFont("Open Sans", 11);
        var bold = new XFont("Open Sans", 14);
        var small = new XFont("Open Sans", 9);
        var page = document.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        var margin = 40d;
        var width = page.Width.Point - margin * 2;
        var y = margin;

        void NewPage()
        {
            gfx.Dispose();
            page = document.AddPage();
            gfx = XGraphics.FromPdfPage(page);
            y = margin;
        }

        void Draw(string text, XFont face, double extra)
        {
            foreach (var line in Wrap(gfx, text, face, width))
            {
                if (y > page.Height.Point - margin - 24)
                {
                    NewPage();
                }

                gfx.DrawString(line, face, XBrushes.Black, new XRect(margin, y, width, 16), XStringFormats.TopLeft);
                y += 14 + extra;
            }
        }

        Draw(model.DocumentTitle, bold, 4);
        foreach (var line in model.HeaderLines.Concat(model.SummaryLines))
        {
            Draw(line, font, 0);
        }

        y += 6;
        if (model.UseTable)
        {
            DrawTable(document, ref page, ref gfx, ref y, model.Rows, font, small, margin);
        }
        else
        {
            foreach (var paragraph in model.Paragraphs)
            {
                Draw(paragraph, font, 2);
            }
        }

        Draw("Всего работ: " + model.Total, font, 2);
        Draw("Дата ____________    Подпись ____________", font, 0);
        gfx.Dispose();
        StampPages(document, small);
        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    public static int PageCount(byte[] pdf)
    {
        using var stream = new MemoryStream(pdf);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        return document.PageCount;
    }

    private static void DrawTable(PdfDocument document, ref PdfPage page, ref XGraphics gfx, ref double y, IReadOnlyList<ReportRow> rows, XFont font, XFont small, double margin)
    {
        var widths = new[] { 28d, 150d, 78d, 130d, 48d, 80d };
        var headers = new[] { "№", "Наименование", "Вид", "Выходные данные", "Объём", "Соавторы" };
        DrawRow(document, ref page, ref gfx, ref y, headers, widths, small, margin, header: true);
        foreach (var row in rows)
        {
            DrawRow(document, ref page, ref gfx, ref y, [row.Number.ToString(), row.Title, row.TypeName, row.Output, row.Volume, row.Coauthors], widths, font, margin, header: false);
        }
    }

    private static void DrawRow(PdfDocument document, ref PdfPage page, ref XGraphics gfx, ref double y, IReadOnlyList<string> cells, IReadOnlyList<double> widths, XFont font, double margin, bool header)
    {
        var wrapped = new List<List<string>>(cells.Count);
        for (var index = 0; index < cells.Count; index++)
        {
            wrapped.Add(Wrap(gfx, cells[index], font, widths[index] - 4));
        }
        var lines = wrapped.Max(x => x.Count);
        var height = lines * 12d + 6;
        if (y + height > page.Height.Point - margin)
        {
            gfx.Dispose();
            page = document.AddPage();
            gfx = XGraphics.FromPdfPage(page);
            y = margin;
        }

        var x = margin;
        for (var index = 0; index < cells.Count; index++)
        {
            gfx.DrawRectangle(header ? XBrushes.LightGray : XBrushes.White, x, y, widths[index], height);
            gfx.DrawRectangle(XPens.Gray, x, y, widths[index], height);
            var lineY = y + 2;
            foreach (var line in wrapped[index])
            {
                gfx.DrawString(line, font, XBrushes.Black, new XRect(x + 2, lineY, widths[index] - 4, 12), XStringFormats.TopLeft);
                lineY += 12;
            }

            x += widths[index];
        }

        y += height;
    }

    private static void StampPages(PdfDocument document, XFont font)
    {
        for (var index = 0; index < document.PageCount; index++)
        {
            var page = document.Pages[index];
            using var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            var text = (index + 1).ToString();
            gfx.DrawString(text, font, XBrushes.Gray, new XRect(0, page.Height.Point - 28, page.Width.Point, 16), XStringFormats.TopCenter);
        }
    }

    private static List<string> Wrap(XGraphics gfx, string? text, XFont font, double width)
    {
        var source = string.IsNullOrWhiteSpace(text) ? "—" : text.Trim();
        var words = source.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var lines = new List<string>();
        var current = "";
        foreach (var word in words)
        {
            var piece = word;
            while (gfx.MeasureString(piece, font).Width > width && piece.Length > 1)
            {
                var cut = Math.Max(1, piece.Length / 2);
                var head = piece[..cut];
                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = "";
                }

                lines.Add(head);
                piece = piece[cut..];
            }

            var trial = current.Length == 0 ? piece : current + " " + piece;
            if (gfx.MeasureString(trial, font).Width <= width)
            {
                current = trial;
            }
            else
            {
                if (current.Length > 0)
                {
                    lines.Add(current);
                }

                current = piece;
            }
        }

        if (current.Length > 0)
        {
            lines.Add(current);
        }

        return lines.Count == 0 ? ["—"] : lines;
    }
}
