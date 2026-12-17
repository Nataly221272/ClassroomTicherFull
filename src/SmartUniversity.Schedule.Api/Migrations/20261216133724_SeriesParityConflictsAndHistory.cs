using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartUniversity.Schedule.Api.Migrations
{
    /// <inheritdoc />
    public partial class SeriesParityConflictsAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LessonChangeHistory_Lessons_LessonId",
                table: "LessonChangeHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory");

            migrationBuilder.AddColumn<Guid>(
                name: "SeriesId",
                table: "Lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "LessonId",
                table: "LessonChangeHistory",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "NewValuesJson",
                table: "LessonChangeHistory",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousValuesJson",
                table: "LessonChangeHistory",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecordedLessonId",
                table: "LessonChangeHistory",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "LessonSeries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Repeat = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DaysOfWeek = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: false),
                    AcademicWeekStart = table.Column<DateOnly>(type: "date", nullable: true),
                    BellScheduleId = table.Column<int>(type: "integer", nullable: true),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    UtcOffsetMinutes = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonSeries", x => x.Id);
                    table.CheckConstraint("CK_LessonSeries_Offset", "\"UtcOffsetMinutes\" BETWEEN -840 AND 840");
                    table.CheckConstraint("CK_LessonSeries_Repeat", "\"Repeat\" IN ('Weekly', 'Biweekly', 'Numerator', 'Denominator')");
                    table.CheckConstraint("CK_LessonSeries_TimeOrder", "\"EndTime\" > \"StartTime\"");
                    table.ForeignKey(
                        name: "FK_LessonSeries_BellSchedule_BellScheduleId",
                        column: x => x.BellScheduleId,
                        principalTable: "BellSchedule",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ScheduleSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    AcademicWeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SeriesId",
                table: "Lessons",
                column: "SeriesId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonChangeHistory_RecordedLessonId_ChangedAt",
                table: "LessonChangeHistory",
                columns: new[] { "RecordedLessonId", "ChangedAt" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory",
                sql: "\"ChangeType\" IN ('Created', 'Updated', 'Rescheduled', 'Cancelled', 'Restored', 'Deleted', 'Imported', 'Completed', 'SeriesUpdated')");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSeries_BellScheduleId",
                table: "LessonSeries",
                column: "BellScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonSeries_OwnerUserId_ValidFrom",
                table: "LessonSeries",
                columns: new[] { "OwnerUserId", "ValidFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleSettings_OwnerUserId",
                table: "ScheduleSettings",
                column: "OwnerUserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_LessonChangeHistory_Lessons_LessonId",
                table: "LessonChangeHistory",
                column: "LessonId",
                principalTable: "Lessons",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Lessons_LessonSeries_SeriesId",
                table: "Lessons",
                column: "SeriesId",
                principalTable: "LessonSeries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LessonChangeHistory_Lessons_LessonId",
                table: "LessonChangeHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_Lessons_LessonSeries_SeriesId",
                table: "Lessons");

            migrationBuilder.DropTable(
                name: "LessonSeries");

            migrationBuilder.DropTable(
                name: "ScheduleSettings");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_SeriesId",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_LessonChangeHistory_RecordedLessonId_ChangedAt",
                table: "LessonChangeHistory");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory");

            migrationBuilder.DropColumn(
                name: "SeriesId",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "NewValuesJson",
                table: "LessonChangeHistory");

            migrationBuilder.DropColumn(
                name: "PreviousValuesJson",
                table: "LessonChangeHistory");

            migrationBuilder.DropColumn(
                name: "RecordedLessonId",
                table: "LessonChangeHistory");

            migrationBuilder.AlterColumn<Guid>(
                name: "LessonId",
                table: "LessonChangeHistory",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory",
                sql: "\"ChangeType\" IN ('Created', 'Updated', 'Cancelled', 'Restored', 'Deleted', 'Imported', 'Completed')");

            migrationBuilder.AddForeignKey(
                name: "FK_LessonChangeHistory_Lessons_LessonId",
                table: "LessonChangeHistory",
                column: "LessonId",
                principalTable: "Lessons",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
