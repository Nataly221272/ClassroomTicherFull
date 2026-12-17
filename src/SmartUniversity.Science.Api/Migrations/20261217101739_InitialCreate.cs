using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartUniversity.Science.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Authors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LastName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    FirstName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    MiddleName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    FullName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    ShortName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AlternativeName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    Orcid = table.Column<string>(type: "character varying(19)", maxLength: 19, nullable: true),
                    ElibraryAuthorId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    SpinCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Affiliation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Authors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ExternalBatchId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReceivedCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedCount = table.Column<int>(type: "integer", nullable: false),
                    LinkedCount = table.Column<int>(type: "integer", nullable: false),
                    SkippedCount = table.Column<int>(type: "integer", nullable: false),
                    RequiresReviewCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorCount = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ResultJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Journals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    AlternativeName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Issn = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    IssnNormalized = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    Eissn = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    EissnNormalized = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    Publisher = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Country = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Website = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Journals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PublicationTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FieldSet = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicationTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScientificMetrics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Origin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PublicationCount = table.Column<int>(type: "integer", nullable: true),
                    CitationCount = table.Column<int>(type: "integer", nullable: true),
                    HIndex = table.Column<int>(type: "integer", nullable: true),
                    MeasuredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScientificMetrics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Publications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    AlternativeTitle = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PublicationTypeId = table.Column<int>(type: "integer", nullable: false),
                    PublicationYear = table.Column<int>(type: "integer", nullable: true),
                    PublicationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: true),
                    Publisher = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PublicationCity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Country = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Volume = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Issue = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    PagesFrom = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    PagesTo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    PageCount = table.Column<int>(type: "integer", nullable: true),
                    Doi = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    DoiNormalized = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    Edn = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    EdnNormalized = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Isbn = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Issn = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Language = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    Abstract = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    Keywords = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByTeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true),
                    ProtectedFields = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Publications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Publications_Journals_JournalId",
                        column: x => x.JournalId,
                        principalTable: "Journals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Publications_PublicationTypes_PublicationTypeId",
                        column: x => x.PublicationTypeId,
                        principalTable: "PublicationTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CitationHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CitationCount = table.Column<int>(type: "integer", nullable: false),
                    MeasuredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CitationHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CitationHistory_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DuplicateCandidates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    LeftPublicationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RightPublicationId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IncomingJson = table.Column<string>(type: "text", nullable: true),
                    MatchKind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DuplicateCandidates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DuplicateCandidates_Publications_LeftPublicationId",
                        column: x => x.LeftPublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_DuplicateCandidates_Publications_RightPublicationId",
                        column: x => x.RightPublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "PublicationAuthors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorOrder = table.Column<int>(type: "integer", nullable: false),
                    IsCorrespondingAuthor = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicationAuthors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PublicationAuthors_Authors_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PublicationAuthors_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PublicationChangeHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangedBy = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    ChangeSource = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PreviousValues = table.Column<string>(type: "text", nullable: true),
                    NewValues = table.Column<string>(type: "text", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicationChangeHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PublicationChangeHistory_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PublicationIndexing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IndexType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Source = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Comment = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicationIndexing", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PublicationIndexing_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PublicationSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ExternalId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ExternalUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FirstImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SourceData = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PublicationSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PublicationSources_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TeacherPublications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    PublicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonalComment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsFavorite = table.Column<bool>(type: "boolean", nullable: false),
                    IncludeInReports = table.Column<bool>(type: "boolean", nullable: false),
                    AddedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeacherPublications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeacherPublications_Publications_PublicationId",
                        column: x => x.PublicationId,
                        principalTable: "Publications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "PublicationTypes",
                columns: new[] { "Id", "Code", "FieldSet", "IsActive", "Name", "SortOrder" },
                values: new object[,]
                {
                    { 1, "Article", "Article", true, "Научная статья", 1 },
                    { 2, "CollectionArticle", "Article", true, "Статья в сборнике", 2 },
                    { 3, "Conference", "Conference", true, "Материалы конференции", 3 },
                    { 4, "Abstract", "Conference", true, "Тезисы доклада", 4 },
                    { 5, "Monograph", "Book", true, "Монография", 5 },
                    { 6, "MonographChapter", "Book", true, "Глава монографии", 6 },
                    { 7, "Textbook", "Book", true, "Учебник", 7 },
                    { 8, "StudyGuide", "Book", true, "Учебное пособие", 8 },
                    { 9, "MethodicalGuide", "Book", true, "Учебно-методическое пособие", 9 },
                    { 10, "MethodicalRecommendations", "Book", true, "Методические рекомендации", 10 },
                    { 11, "Patent", "Patent", true, "Патент", 11 },
                    { 12, "SoftwareCertificate", "Patent", true, "Свидетельство о регистрации программы", 12 },
                    { 13, "Dissertation", "Dissertation", true, "Диссертация", 13 },
                    { 14, "DissertationAbstract", "Dissertation", true, "Автореферат", 14 },
                    { 15, "Preprint", "Preprint", true, "Препринт", 15 },
                    { 16, "Other", "Generic", true, "Другие публикации", 16 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Authors_ElibraryAuthorId",
                table: "Authors",
                column: "ElibraryAuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_Authors_Orcid",
                table: "Authors",
                column: "Orcid");

            migrationBuilder.CreateIndex(
                name: "IX_CitationHistory_PublicationId_SourceType_MeasuredAt",
                table: "CitationHistory",
                columns: new[] { "PublicationId", "SourceType", "MeasuredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DuplicateCandidates_LeftPublicationId",
                table: "DuplicateCandidates",
                column: "LeftPublicationId");

            migrationBuilder.CreateIndex(
                name: "IX_DuplicateCandidates_RightPublicationId",
                table: "DuplicateCandidates",
                column: "RightPublicationId");

            migrationBuilder.CreateIndex(
                name: "IX_DuplicateCandidates_TeacherId_Status",
                table: "DuplicateCandidates",
                columns: new[] { "TeacherId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_TeacherId_SourceType_ExternalBatchId",
                table: "ImportBatches",
                columns: new[] { "TeacherId", "SourceType", "ExternalBatchId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Journals_EissnNormalized",
                table: "Journals",
                column: "EissnNormalized");

            migrationBuilder.CreateIndex(
                name: "IX_Journals_IssnNormalized",
                table: "Journals",
                column: "IssnNormalized");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationAuthors_AuthorId",
                table: "PublicationAuthors",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationAuthors_PublicationId_AuthorId",
                table: "PublicationAuthors",
                columns: new[] { "PublicationId", "AuthorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublicationAuthors_PublicationId_AuthorOrder",
                table: "PublicationAuthors",
                columns: new[] { "PublicationId", "AuthorOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PublicationChangeHistory_PublicationId",
                table: "PublicationChangeHistory",
                column: "PublicationId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationIndexing_PublicationId_IndexType",
                table: "PublicationIndexing",
                columns: new[] { "PublicationId", "IndexType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Publications_DoiNormalized",
                table: "Publications",
                column: "DoiNormalized",
                unique: true,
                filter: "\"DoiNormalized\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Publications_EdnNormalized",
                table: "Publications",
                column: "EdnNormalized",
                unique: true,
                filter: "\"EdnNormalized\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Publications_JournalId",
                table: "Publications",
                column: "JournalId");

            migrationBuilder.CreateIndex(
                name: "IX_Publications_PublicationTypeId",
                table: "Publications",
                column: "PublicationTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Publications_PublicationYear",
                table: "Publications",
                column: "PublicationYear");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationSources_PublicationId",
                table: "PublicationSources",
                column: "PublicationId");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationSources_SourceType_ExternalId",
                table: "PublicationSources",
                columns: new[] { "SourceType", "ExternalId" },
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PublicationTypes_Code",
                table: "PublicationTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScientificMetrics_TeacherId_SourceType_MeasuredAt",
                table: "ScientificMetrics",
                columns: new[] { "TeacherId", "SourceType", "MeasuredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublications_PublicationId",
                table: "TeacherPublications",
                column: "PublicationId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublications_TeacherId",
                table: "TeacherPublications",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_TeacherPublications_TeacherId_PublicationId",
                table: "TeacherPublications",
                columns: new[] { "TeacherId", "PublicationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CitationHistory");

            migrationBuilder.DropTable(
                name: "DuplicateCandidates");

            migrationBuilder.DropTable(
                name: "ImportBatches");

            migrationBuilder.DropTable(
                name: "PublicationAuthors");

            migrationBuilder.DropTable(
                name: "PublicationChangeHistory");

            migrationBuilder.DropTable(
                name: "PublicationIndexing");

            migrationBuilder.DropTable(
                name: "PublicationSources");

            migrationBuilder.DropTable(
                name: "ScientificMetrics");

            migrationBuilder.DropTable(
                name: "TeacherPublications");

            migrationBuilder.DropTable(
                name: "Authors");

            migrationBuilder.DropTable(
                name: "Publications");

            migrationBuilder.DropTable(
                name: "Journals");

            migrationBuilder.DropTable(
                name: "PublicationTypes");
        }
    }
}
