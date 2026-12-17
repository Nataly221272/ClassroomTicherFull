using SmartUniversity.DocumentImport.Api.Services.DocumentReaders;
using SmartUniversity.DocumentImport.Api.Services.ScheduleParsers;
using SmartUniversity.DocumentImport.Api.Services.Validation;

namespace SmartUniversity.DocumentImport.Tests;

public sealed class RecognitionTests
{
    private static readonly TeacherCard Teacher = new()
    {
        UserId = "teacher-1",
        LastName = "Надькин",
        FirstName = "Леонид",
        MiddleName = "Юрьевич"
    };

    [Fact]
    public void Merged_date_cell_is_inherited_by_the_next_row()
    {
        var path = Write(SampleDocuments.DatedDocx(), ".docx");
        var content = new DocxDocumentReader().Read(path, 30);
        var table = Assert.Single(content.Pages).Tables[0];
        var inherited = table.Rows[2].Cells[0];
        Assert.True(inherited.VerticalContinuation);
        Assert.Equal("15.12.2026", inherited.Text);
    }

    [Fact]
    public void Dated_template_reads_the_merged_date_and_the_other_teacher()
    {
        var outcome = Parse(SampleDocuments.DatedDocx(), ".docx", null, null);
        Assert.Equal("Dated", outcome.TemplateType);
        Assert.Equal(3, outcome.Lessons.Count);
        Assert.Equal("Управление проектами", outcome.Lessons[0].Subject);
        Assert.Equal(new DateOnly(2026, 12, 15), outcome.Lessons[1].Date);
        Assert.Equal("Базы данных", outcome.Lessons[1].Subject);
        Assert.Equal("Лекция", outcome.Lessons[1].LessonType);
        Assert.Contains("Иванов", outcome.Lessons[2].TeacherRaw);
    }

    [Fact]
    public void Weekly_template_expands_across_two_weeks()
    {
        var outcome = Parse(SampleDocuments.WeeklyDocx(), ".docx", new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 18));
        Assert.Equal("Weekly", outcome.TemplateType);
        Assert.Equal(4, outcome.Lessons.Count);
        Assert.Contains(outcome.Lessons, x => x.Date == new DateOnly(2026, 12, 7) && x.Subject == "Информатика");
        Assert.Contains(outcome.Lessons, x => x.Date == new DateOnly(2026, 12, 14) && x.Subject == "Информатика");
        Assert.Contains(outcome.Lessons, x => x.Date == new DateOnly(2026, 12, 9) && x.Subject == "Базы данных");
        Assert.Contains(outcome.Lessons, x => x.Date == new DateOnly(2026, 12, 16) && x.Subject == "Базы данных");
    }

    [Fact]
    public void Parity_uses_academic_week_start_not_calendar_parity()
    {
        var outcome = Parse(SampleDocuments.ParityDocx(), ".docx", new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 20));
        Assert.Equal("Parity", outcome.TemplateType);
        var math = Assert.Single(outcome.Lessons, x => x.Subject == "Математика");
        var physics = Assert.Single(outcome.Lessons, x => x.Subject == "Физика");
        Assert.Equal(new DateOnly(2026, 12, 7), math.Date);
        Assert.Equal(new DateOnly(2026, 12, 14), physics.Date);
        Assert.Equal("Numerator", math.WeekKind);
        Assert.Equal("Denominator", physics.WeekKind);
        Assert.Equal(new TimeOnly(8, 0), math.Start);
    }

    [Fact]
    public void Column_groups_read_the_filled_cell_only()
    {
        var outcome = Parse(SampleDocuments.ColumnDocx(), ".docx", null, null);
        Assert.Equal("ColumnGroups", outcome.TemplateType);
        var lesson = Assert.Single(outcome.Lessons);
        Assert.Equal("Информатика", lesson.Subject);
        Assert.Equal("ИС-21", Assert.Single(lesson.Groups));
        Assert.Equal("101", lesson.Room);
        Assert.Equal("Надькин Л.Ю.", lesson.TeacherRaw);
        Assert.Equal(new DateOnly(2026, 12, 7), lesson.Date);
    }

    [Fact]
    public void Session_marks_a_row_without_a_room()
    {
        var outcome = Parse(SampleDocuments.SessionDocx(), ".docx", null, null);
        Assert.Equal("Session", outcome.TemplateType);
        Assert.Equal(2, outcome.Lessons.Count);
        Assert.Equal("Экзамен", outcome.Lessons[0].LessonType);
        Assert.Null(outcome.Lessons[1].Room);
    }

    [Theory]
    [InlineData("Надькин Леонид Юрьевич", "Exact")]
    [InlineData("Надькин Л. Ю.", "Exact")]
    [InlineData("Надькин Л.Ю.", "Exact")]
    [InlineData("доц. Надькин Л.Ю.", "Exact")]
    [InlineData("Надькин Л.Ю., доцент", "Exact")]
    [InlineData("Надькин", "Probable")]
    [InlineData("Надкин Л.Ю.", "Probable")]
    [InlineData("Иванов И.И.", "None")]
    public void Teacher_name_variants_have_three_levels(string raw, string level)
    {
        var match = TeacherMatcher.Match(raw, Teacher, []);
        Assert.Equal(level, match.Level);
        Assert.Equal(level == "Exact" ? Teacher.UserId : null, match.UserId);
    }

    [Fact]
    public void Namesake_with_the_same_initials_is_not_chosen()
    {
        var namesake = new TeacherCard { LastName = "Надькин", FirstName = "Леонид", MiddleName = "Юрьевич" };
        var match = TeacherMatcher.Match("Надькин Л.Ю.", Teacher, [namesake]);
        Assert.Equal("Ambiguous", match.Level);
        Assert.Null(match.UserId);
    }

    [Fact]
    public void Alias_matches_when_the_profile_spelling_differs()
    {
        var card = new TeacherCard
        {
            UserId = Teacher.UserId,
            LastName = "Надькин",
            FirstName = "Леонид",
            MiddleName = "Юрьевич",
            Aliases = ["Надькин Л.Ю."]
        };
        var match = TeacherMatcher.Match("Надькин Л.Ю.", card, []);
        Assert.Equal("Exact", match.Level);
    }

    [Fact]
    public void Xlsx_merged_date_matches_the_docx_table()
    {
        var path = Write(SampleDocuments.DatedXlsx(), ".xlsx");
        var content = new XlsxDocumentReader().Read(path, 30);
        var inherited = Assert.Single(Assert.Single(content.Pages).Tables).Rows.Single(row => row.Index == 2).Cells.Single(cell => cell.Column == 0);
        Assert.True(inherited.VerticalContinuation);
        Assert.Equal("15.12.2026", inherited.Text);
        var outcome = ParseContent(content, null, null);
        Assert.Equal("Dated", outcome.TemplateType);
        Assert.Equal(3, outcome.Lessons.Count);
        Assert.Equal(new DateOnly(2026, 12, 15), outcome.Lessons[1].Date);
        Assert.Equal("Базы данных", outcome.Lessons[1].Subject);
        Assert.Contains("Иванов", outcome.Lessons[2].TeacherRaw);
    }

    [Fact]
    public void Xlsx_column_groups_read_the_filled_cell()
    {
        var path = Write(SampleDocuments.ColumnXlsx(), ".xlsx");
        var outcome = ParseContent(new XlsxDocumentReader().Read(path, 30), null, null);
        Assert.Equal("ColumnGroups", outcome.TemplateType);
        var lesson = Assert.Single(outcome.Lessons);
        Assert.Equal("Информатика", lesson.Subject);
        Assert.Equal("ИС-21", Assert.Single(lesson.Groups));
        Assert.Equal("101", lesson.Room);
        Assert.Equal("Надькин Л.Ю.", lesson.TeacherRaw);
        Assert.Equal(new DateOnly(2026, 12, 7), lesson.Date);
    }

    [Fact]
    public void Xlsx_excel_date_serial_becomes_calendar_text()
    {
        var path = Write(SampleDocuments.ExcelDateXlsx(), ".xlsx");
        var page = contentPages(path);
        var cell = Assert.Single(Assert.Single(page.Tables).Rows).Cells.Single();
        Assert.Equal("15.12.2026", cell.Text);
    }

    private static DocumentPage contentPages(string path) => Assert.Single(new XlsxDocumentReader().Read(path, 30).Pages);

    private static ParseOutcome Parse(byte[] bytes, string extension, DateOnly? from, DateOnly? to)
    {
        var path = Write(bytes, extension);
        var content = new DocxDocumentReader().Read(path, 30);
        return ParseContent(content, from, to);
    }

    private static ParseOutcome ParseContent(DocumentContent content, DateOnly? from, DateOnly? to)
    {
        var parsers = new ScheduleParserSet(
        [
            new DatedScheduleParser(),
            new WeeklyScheduleParser(),
            new ParityScheduleParser(),
            new ColumnGroupScheduleParser(),
            new SessionScheduleParser()
        ]);
        return parsers.Parse(content, new ParseContext
        {
            PeriodFrom = from,
            PeriodTo = to,
            AcademicWeekStart = new DateOnly(2026, 12, 7),
            Bells = [new BellPair { PairNumber = 1, StartsAt = new TimeOnly(8, 0), EndsAt = new TimeOnly(9, 30) }]
        }, null);
    }

    private static string Write(byte[] bytes, string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), "su-sample-" + Guid.NewGuid().ToString("N") + extension);
        File.WriteAllBytes(path, bytes);
        return path;
    }
}
