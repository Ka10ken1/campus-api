using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update_StudyPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_studied_at",
                schema: "study_plans",
                table: "study_plan_topics");

            migrationBuilder.AddColumn<Guid>(
                name: "media_store_id",
                schema: "study_plans",
                table: "study_plans",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateOnly>(
                name: "last_studied_on",
                schema: "study_plans",
                table: "study_plan_topics",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_study_plans_media_store_id",
                schema: "study_plans",
                table: "study_plans",
                column: "media_store_id",
                unique: true);

            migrationBuilder.InsertData(
                schema: "file_storage",
                table: "buckets",
                columns: new[] { "id", "allowed_content_types", "is_public", "key", "max_size_bytes" },
                values: new object[] { new Guid("40000000-0000-0000-0000-000000000003"), new List<string> { "image/jpeg", "image/png", "image/webp", "application/pdf" }, false, "study-plan-files", 52428800L });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "file_storage",
                table: "buckets",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000003"));

            migrationBuilder.DropIndex(
                name: "ix_study_plans_media_store_id",
                schema: "study_plans",
                table: "study_plans");

            migrationBuilder.DropColumn(
                name: "media_store_id",
                schema: "study_plans",
                table: "study_plans");

            migrationBuilder.DropColumn(
                name: "last_studied_on",
                schema: "study_plans",
                table: "study_plan_topics");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "last_studied_at",
                schema: "study_plans",
                table: "study_plan_topics",
                type: "timestamp with time zone",
                nullable: true);
        }
    }
}
