using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update_UniversityEmails_AddUniqueIndexOnUserAndNormalizedEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.DropIndex(
                name: "ix_university_emails_user_id",
                table: "university_emails");

            migrationBuilder.Sql(@"
                UPDATE university_emails
                SET normalized_email = regexp_replace(normalized_email, '\+[^@]*@', '@')
                WHERE normalized_email ~ '\+[^@]*@';");

            migrationBuilder.Sql(@"
                UPDATE university_emails e
                SET deleted_on = now()
                FROM (
                    SELECT id, row_number() OVER (
                        PARTITION BY user_id, normalized_email
                        ORDER BY (verified_at IS NULL), verified_at, id) AS rn
                    FROM university_emails
                    WHERE deleted_on IS NULL
                ) d
                WHERE e.id = d.id AND d.rn > 1;");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true,
                filter: "verified_at IS NOT NULL AND deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails",
                columns: new[] { "user_id", "normalized_email" },
                unique: true,
                filter: "deleted_on IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.DropIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_user_id",
                table: "university_emails",
                column: "user_id");
        }
    }
}
