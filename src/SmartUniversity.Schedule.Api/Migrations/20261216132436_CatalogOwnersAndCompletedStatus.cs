using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartUniversity.Schedule.Api.Migrations
{
    /// <inheritdoc />
    public partial class CatalogOwnersAndCompletedStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Subjects_Code",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_Name",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_StudentGroups_Name",
                table: "StudentGroups");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Lessons_Status",
                table: "Lessons");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory");

            migrationBuilder.DropIndex(
                name: "IX_Classrooms_Building_Room",
                table: "Classrooms");

            migrationBuilder.DropIndex(
                name: "IX_BellSchedule_PairNumber",
                table: "BellSchedule");

            migrationBuilder.AddColumn<string>(
                name: "OwnerUserId",
                table: "Subjects",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerUserId",
                table: "StudentGroups",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerUserId",
                table: "Classrooms",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OwnerUserId",
                table: "BellSchedule",
                type: "character varying(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_Code",
                table: "Subjects",
                column: "Code");

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_OwnerUserId_Name",
                table: "Subjects",
                columns: new[] { "OwnerUserId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentGroups_OwnerUserId_Name",
                table: "StudentGroups",
                columns: new[] { "OwnerUserId", "Name" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Lessons_Status",
                table: "Lessons",
                sql: "\"Status\" IN ('Scheduled', 'Cancelled', 'Completed')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory",
                sql: "\"ChangeType\" IN ('Created', 'Updated', 'Cancelled', 'Restored', 'Deleted', 'Imported', 'Completed')");

            migrationBuilder.CreateIndex(
                name: "IX_Classrooms_OwnerUserId_Building_Room",
                table: "Classrooms",
                columns: new[] { "OwnerUserId", "Building", "Room" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BellSchedule_OwnerUserId_PairNumber",
                table: "BellSchedule",
                columns: new[] { "OwnerUserId", "PairNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Subjects_Code",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_Subjects_OwnerUserId_Name",
                table: "Subjects");

            migrationBuilder.DropIndex(
                name: "IX_StudentGroups_OwnerUserId_Name",
                table: "StudentGroups");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Lessons_Status",
                table: "Lessons");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory");

            migrationBuilder.DropIndex(
                name: "IX_Classrooms_OwnerUserId_Building_Room",
                table: "Classrooms");

            migrationBuilder.DropIndex(
                name: "IX_BellSchedule_OwnerUserId_PairNumber",
                table: "BellSchedule");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "StudentGroups");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "Classrooms");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "BellSchedule");

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_Code",
                table: "Subjects",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subjects_Name",
                table: "Subjects",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGroups_Name",
                table: "StudentGroups",
                column: "Name",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Lessons_Status",
                table: "Lessons",
                sql: "\"Status\" IN ('Scheduled', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonChangeHistory_ChangeType",
                table: "LessonChangeHistory",
                sql: "\"ChangeType\" IN ('Created', 'Updated', 'Cancelled', 'Restored', 'Deleted', 'Imported')");

            migrationBuilder.CreateIndex(
                name: "IX_Classrooms_Building_Room",
                table: "Classrooms",
                columns: new[] { "Building", "Room" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BellSchedule_PairNumber",
                table: "BellSchedule",
                column: "PairNumber",
                unique: true);
        }
    }
}
