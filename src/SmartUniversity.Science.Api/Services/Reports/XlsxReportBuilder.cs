using ClosedXML.Excel;

namespace SmartUniversity.Science.Api.Services.Reports;

public static class XlsxReportBuilder
{
    public static byte[] Build(ReportModel model)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Публикации");
        var headers = new[]
        {
            "№", "Название", "Вид работы", "Год", "Авторы", "Соавторы", "Журнал или сборник",
            "Выходные данные", "Объём", "DOI", "EDN", "Язык", "Индексация", "Цитирования",
            "Источник цитирования", "Ссылка", "Библиографическое описание"
        };
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
            sheet.Cell(1, column + 1).Style.Font.Bold = true;
        }

        for (var index = 0; index < model.Rows.Count; index++)
        {
            var row = model.Rows[index];
            var line = index + 2;
            sheet.Cell(line, 1).Value = row.Number;
            sheet.Cell(line, 2).Value = row.Title;
            sheet.Cell(line, 3).Value = row.TypeName;
            if (row.Year is int year)
            {
                sheet.Cell(line, 4).Value = year;
            }

            sheet.Cell(line, 5).Value = row.Authors;
            sheet.Cell(line, 6).Value = row.Coauthors;
            sheet.Cell(line, 7).Value = row.Journal ?? "";
            sheet.Cell(line, 8).Value = row.Output;
            sheet.Cell(line, 9).Value = row.Volume;
            sheet.Cell(line, 10).Value = row.Doi ?? "";
            sheet.Cell(line, 11).Value = row.Edn ?? "";
            sheet.Cell(line, 12).Value = row.Language ?? "";
            sheet.Cell(line, 13).Value = row.Indexing;
            if (row.Citations is int citations)
            {
                sheet.Cell(line, 14).Value = citations;
            }

            sheet.Cell(line, 15).Value = row.CitationSource ?? "";
            sheet.Cell(line, 16).Value = row.Url ?? "";
            sheet.Cell(line, 17).Value = row.Bibliography;
        }

        var used = sheet.Range(1, 1, Math.Max(1, model.Rows.Count + 1), headers.Length);
        used.SetAutoFilter();
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(1, 80);
        foreach (var column in sheet.Columns())
        {
            if (column.Width > 60)
            {
                column.Width = 60;
            }
        }

        var stats = workbook.AddWorksheet("Статистика");
        stats.Cell(1, 1).Value = "Показатель";
        stats.Cell(1, 2).Value = "Значение";
        stats.Cell(1, 1).Style.Font.Bold = true;
        stats.Cell(1, 2).Style.Font.Bold = true;
        var statRow = 2;
        foreach (var (name, value) in model.Statistics)
        {
            stats.Cell(statRow, 1).Value = name;
            stats.Cell(statRow, 2).Value = value;
            statRow++;
        }

        stats.Cell(statRow, 1).Value = "Всего работ в отчёте";
        stats.Cell(statRow, 2).Value = model.Total;
        stats.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
