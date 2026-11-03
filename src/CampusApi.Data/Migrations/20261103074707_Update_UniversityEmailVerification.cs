using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update_UniversityEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_verification_token_hash",
                table: "university_emails");

            migrationBuilder.RenameColumn(
                name: "verification_token_hash",
                table: "university_emails",
                newName: "verification_code_hash");

            migrationBuilder.RenameColumn(
                name: "token_expires_at",
                table: "university_emails",
                newName: "code_expires_at");

            migrationBuilder.AddColumn<int>(
                name: "verification_attempts",
                table: "university_emails",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "verification_attempts",
                table: "university_emails");

            migrationBuilder.RenameColumn(
                name: "verification_code_hash",
                table: "university_emails",
                newName: "verification_token_hash");

            migrationBuilder.RenameColumn(
                name: "code_expires_at",
                table: "university_emails",
                newName: "token_expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_verification_token_hash",
                table: "university_emails",
                column: "verification_token_hash");
        }
    }
}
