using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartUniversity.Schedule.Api.Migrations
{
    /// <inheritdoc />
    public partial class ImportExternalIdAndIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "Lessons",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ImportedAt",
                table: "Lessons",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ManuallyEditedAt",
                table: "Lessons",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "ImportBatches",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultJson",
                table: "ImportBatches",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_OwnerUserId_ExternalId",
                table: "Lessons",
                columns: new[] { "OwnerUserId", "ExternalId" },
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatches_OwnerUserId_IdempotencyKey",
                table: "ImportBatches",
                columns: new[] { "OwnerUserId", "IdempotencyKey" },
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lessons_OwnerUserId_ExternalId",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_ImportBatches_OwnerUserId_IdempotencyKey",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "ImportedAt",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "ManuallyEditedAt",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "ImportBatches");

            migrationBuilder.DropColumn(
                name: "ResultJson",
                table: "ImportBatches");
        }
    }
}
