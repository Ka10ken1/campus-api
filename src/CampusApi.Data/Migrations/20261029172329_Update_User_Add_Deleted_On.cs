using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update_User_Add_Deleted_On : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_on",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_on",
                table: "university_emails",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true,
                filter: "deleted_on IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.DropColumn(
                name: "deleted_on",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deleted_on",
                table: "university_emails");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true);
        }
    }
}
