using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Xlsx = DocumentFormat.OpenXml.Spreadsheet;

namespace SmartUniversity.DocumentImport.Tests;

internal static class SampleDocuments
{
    public static byte[] DatedDocx() => Docx(
        new Paragraph(new Run(new Text("Расписание заочного отделения"))),
        Table(
            Row("Дата", "Пара", "Время", "Дисциплина", "Вид", "Группа", "Аудитория", "Преподаватель"),
            Row(Cell("15.12.2026", MergedCellValues.Restart), Cell("2"), Cell("09:40-11:10"), Cell("Управление проектами"), Cell("Лабораторная"), Cell("РИУПО-31"), Cell("305"), Cell("Надькин Л.Ю.")),
            Row(Cell("", MergedCellValues.Continue), Cell("3"), Cell("11:20-12:50"), Cell("Базы данных"), Cell("Лекция"), Cell("ИС-21"), Cell("101"), Cell("доц. Надькин Л.Ю.")),
            Row("16.12.2026", "1", "08:00-09:30", "Математика", "Практика", "ПИ-31", "12", "Иванов И.И.")));

    public static byte[] WeeklyDocx() => Docx(Table(
        Row("День", "Пара", "Время", "Дисциплина", "Вид", "Группа", "Аудитория", "Преподаватель"),
        Row("Понедельник", "1", "09:00-10:30", "Информатика", "Лекция", "ИС-21", "101", "Надькин Л. Ю."),
        Row("Среда", "2", "10:40-12:10", "Базы данных", "Практика", "ИС-22", "204", "Надькин Л.Ю.")));

    public static byte[] ParityDocx() => Docx(Table(
        Row("День", "Пара", "Вид", "Числитель", "Знаменатель", "Группа", "Аудитория", "Преподаватель"),
        Row("Понедельник", "1", "Лекция", "Математика", "Физика", "ПИ-31", "12", "Надькин Л.Ю.")));

    public static byte[] ColumnDocx() => Docx(
        new Paragraph(new Run(new Text("07.12.2026"))),
        Table(
            Row("Пара", "Время", "ИС-21", "ИС-22"),
            Row(Cell("1"), Cell("09:00-10:30"), Multiline("Информатика", "Лекция", "Надькин Л.Ю.", "101"), Cell(""))));

    public static byte[] SessionDocx() => Docx(Table(
        Row("Дата", "Группа", "Дисциплина", "Вид", "Аудитория", "Преподаватель"),
        Row("20.01.2027", "ИС-21", "Базы данных", "Экзамен", "204", "Надькин Л.Ю."),
        Row("21.01.2027", "ИС-21", "Сети", "Консультация", "", "Надькин Л.Ю.")));

    public static byte[] DatedXlsx() => Sheet(
        [
            ["Дата", "Пара", "Время", "Дисциплина", "Вид", "Группа", "Аудитория", "Преподаватель"],
            ["15.12.2026", "2", "09:40-11:10", "Управление проектами", "Лабораторная", "РИУПО-31", "305", "Надькин Л.Ю."],
            ["", "3", "11:20-12:50", "Базы данных", "Лекция", "ИС-21", "101", "доц. Надькин Л.Ю."],
            ["16.12.2026", "1", "08:00-09:30", "Математика", "Практика", "ПИ-31", "12", "Иванов И.И."]
        ],
        ["A2:A3"]);

    public static byte[] ColumnXlsx() => Sheet(
        [
            ["07.12.2026", "", "", ""],
            ["Пара", "Время", "ИС-21", "ИС-22"],
            ["1", "09:00-10:30", "Информатика\nЛекция\nНадькин Л.Ю.\n101", ""]
        ],
        []);

    public static byte[] ExcelDateXlsx()
    {
        var serial = new DateTime(2026, 12, 15).ToOADate().ToString(CultureInfo.InvariantCulture);
        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook, true))
        {
            var workbook = document.AddWorkbookPart();
            workbook.Workbook = new Xlsx.Workbook();
            var styles = workbook.AddNewPart<WorkbookStylesPart>();
            styles.Stylesheet = new Xlsx.Stylesheet(
                new Xlsx.Fonts(new Xlsx.Font()),
                new Xlsx.Fills(new Xlsx.Fill(new Xlsx.PatternFill { PatternType = Xlsx.PatternValues.None })),
                new Xlsx.Borders(new Xlsx.Border()),
                new Xlsx.CellFormats(
                    new Xlsx.CellFormat(),
                    new Xlsx.CellFormat { NumberFormatId = 14, ApplyNumberFormat = true }));
            var worksheetPart = workbook.AddNewPart<WorksheetPart>();
            var row = new Xlsx.Row { RowIndex = 1 };
            row.Append(new Xlsx.Cell
            {
                CellReference = "A1",
                StyleIndex = 1,
                CellValue = new Xlsx.CellValue(serial)
            });
            worksheetPart.Worksheet = new Xlsx.Worksheet(new Xlsx.SheetData(row));
            workbook.Workbook.Append(new Xlsx.Sheets(new Xlsx.Sheet
            {
                Id = workbook.GetIdOfPart(worksheetPart),
                SheetId = 1,
                Name = "Дата"
            }));
            workbook.Workbook.Save();
        }

        return stream.ToArray();
    }

    private static byte[] Sheet(string[][] rows, IReadOnlyList<string> merges)
    {
        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook, true))
        {
            var workbook = document.AddWorkbookPart();
            workbook.Workbook = new Xlsx.Workbook();
            var worksheetPart = workbook.AddNewPart<WorksheetPart>();
            var data = new Xlsx.SheetData();
            for (var rowIndex = 0; rowIndex < rows.Length; rowIndex++)
            {
                var row = new Xlsx.Row { RowIndex = (uint)(rowIndex + 1) };
                for (var column = 0; column < rows[rowIndex].Length; column++)
                {
                    if (rows[rowIndex][column].Length == 0)
                    {
                        continue;
                    }

                    row.Append(new Xlsx.Cell
                    {
                        CellReference = ColumnName(column) + (rowIndex + 1),
                        DataType = Xlsx.CellValues.InlineString,
                        InlineString = new Xlsx.InlineString(new Xlsx.Text(rows[rowIndex][column]) { Space = SpaceProcessingModeValues.Preserve })
                    });
                }

                data.Append(row);
            }

            var worksheet = new Xlsx.Worksheet(data);
            if (merges.Count > 0)
            {
                var merged = new Xlsx.MergeCells();
                foreach (var merge in merges)
                {
                    merged.Append(new Xlsx.MergeCell { Reference = merge });
                }

                worksheet.Append(merged);
            }

            worksheetPart.Worksheet = worksheet;
            workbook.Workbook.Append(new Xlsx.Sheets(new Xlsx.Sheet
            {
                Id = workbook.GetIdOfPart(worksheetPart),
                SheetId = 1,
                Name = "Расписание"
            }));
            workbook.Workbook.Save();
        }

        return stream.ToArray();
    }

    private static string ColumnName(int column)
    {
        var name = string.Empty;
        var index = column + 1;
        while (index > 0)
        {
            index--;
            name = (char)('A' + (index % 26)) + name;
            index /= 26;
        }

        return name;
    }

    private static byte[] Docx(params OpenXmlElement[] body)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var main = document.AddMainDocumentPart();
            main.Document = new Document(new Body(body));
            main.Document.Save();
        }

        return stream.ToArray();
    }

    private static Table Table(params TableRow[] rows) => new(rows);

    private static TableRow Row(params string[] cells) => new(cells.Select(cell => Cell(cell)));

    private static TableRow Row(params TableCell[] cells) => new(cells);

    private static TableCell Cell(string text, MergedCellValues? merge = null)
    {
        var cell = new TableCell();
        if (merge is not null)
        {
            cell.Append(new TableCellProperties(new VerticalMerge { Val = merge }));
        }

        cell.Append(new Paragraph(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve })));
        return cell;
    }

    private static TableCell Multiline(params string[] lines)
    {
        var cell = new TableCell();
        foreach (var line in lines)
        {
            cell.Append(new Paragraph(new Run(new Text(line) { Space = SpaceProcessingModeValues.Preserve })));
        }

        return cell;
    }
}
