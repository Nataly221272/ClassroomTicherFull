using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartUniversity.DocumentImport.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    FileFormat = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecognitionTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ParserType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Configuration = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecognitionTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TeacherSpellings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherSpellings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportJobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Stage = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    TemplateType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    RequestedTemplate = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    PeriodFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    PeriodTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ParserVersion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    TeacherLastName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TeacherFirstName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    TeacherMiddleName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    AcademicWeekStart = table.Column<DateOnly>(type: "date", nullable: true),
                    BellsJson = table.Column<string>(type: "text", nullable: true),
                    SpellingsJson = table.Column<string>(type: "text", nullable: true),
                    ContextWarning = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ScheduleBatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    PreviousJobId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    UtcOffsetMinutes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportJobs_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ExtractedLessons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherName = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    TeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    TeacherMatch = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LessonDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DayOfWeek = table.Column<int>(type: "integer", nullable: true),
                    PairNumber = table.Column<short>(type: "smallint", nullable: true),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    LessonType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Groups = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Classroom = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Building = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    OriginalText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PageNumber = table.Column<int>(type: "integer", nullable: true),
                    SourcePosition = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    RecognitionStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    IsExcluded = table.Column<bool>(type: "boolean", nullable: false),
                    WeekKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ExternalId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    OcrConfidence = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtractedLessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExtractedLessons_ImportJobs_ImportJobId",
                        column: x => x.ImportJobId,
                        principalTable: "ImportJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportResults",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExternalBatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedCount = table.Column<int>(type: "integer", nullable: false),
                    SkippedCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorCount = table.Column<int>(type: "integer", nullable: false),
                    AmbiguousCount = table.Column<int>(type: "integer", nullable: false),
                    ResponseData = table.Column<string>(type: "text", nullable: true),
                    ErrorMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Delivered = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportResults_ImportJobs_ImportJobId",
                        column: x => x.ImportJobId,
                        principalTable: "ImportJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ImportWarnings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportJobId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtractedLessonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ErrorCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportWarnings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportWarnings_ExtractedLessons_ExtractedLessonId",
                        column: x => x.ExtractedLessonId,
                        principalTable: "ExtractedLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ImportWarnings_ImportJobs_ImportJobId",
                        column: x => x.ImportJobId,
                        principalTable: "ImportJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "RecognitionTemplates",
                columns: new[] { "Id", "Configuration", "Description", "IsActive", "Name", "ParserType" },
                values: new object[,]
                {
                    { 1, "{}", "Занятия на конкретные календарные даты. Пустая ячейка даты наследует дату объединённой ячейки.", true, "Даты", "Dated" },
                    { 2, "{}", "Дни недели без календарных дат. Период задаёт пользователь при запуске.", true, "Неделя", "Weekly" },
                    { 3, "{}", "Чередование недель от даты AcademicWeekStart сервиса Schedule, не от чётности календарной недели.", true, "Числитель и знаменатель", "Parity" },
                    { 4, "{}", "Каждый столбец заголовка — учебная группа, в ячейке предмет, вид, преподаватель и аудитория.", true, "Группы по столбцам", "ColumnGroups" },
                    { 5, "{}", "Экзамены, зачёты и консультации на конкретные даты.", true, "Сессия", "Session" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_UserId_Sha256",
                table: "Documents",
                columns: new[] { "UserId", "Sha256" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_UserId_UploadedAt",
                table: "Documents",
                columns: new[] { "UserId", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExtractedLessons_ImportJobId_ExternalId",
                table: "ExtractedLessons",
                columns: new[] { "ImportJobId", "ExternalId" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportJobs_DocumentId",
                table: "ImportJobs",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportJobs_Status",
                table: "ImportJobs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ImportJobs_UserId_CreatedAt",
                table: "ImportJobs",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportResults_ImportJobId",
                table: "ImportResults",
                column: "ImportJobId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportWarnings_ExtractedLessonId",
                table: "ImportWarnings",
                column: "ExtractedLessonId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportWarnings_ImportJobId",
                table: "ImportWarnings",
                column: "ImportJobId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherSpellings_UserId",
                table: "TeacherSpellings",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportResults");

            migrationBuilder.DropTable(
                name: "ImportWarnings");

            migrationBuilder.DropTable(
                name: "RecognitionTemplates");

            migrationBuilder.DropTable(
                name: "TeacherSpellings");

            migrationBuilder.DropTable(
                name: "ExtractedLessons");

            migrationBuilder.DropTable(
                name: "ImportJobs");

            migrationBuilder.DropTable(
                name: "Documents");
        }
    }
}
