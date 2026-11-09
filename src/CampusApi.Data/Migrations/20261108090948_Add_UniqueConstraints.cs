using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_UniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_enrollments_user_id",
                table: "enrollments");

            migrationBuilder.AddColumn<string>(
                name: "direct_key",
                table: "conversations",
                type: "character varying(73)",
                maxLength: 73,
                nullable: true);

            migrationBuilder.Sql("""
                WITH pairs AS (
                    SELECT c.id,
                           c.created_at,
                           min(p.user_id::text COLLATE "C") || ':' || max(p.user_id::text COLLATE "C") AS key
                    FROM conversations c
                    JOIN conversation_participants p ON p.conversation_id = c.id
                    WHERE c.type = 'Direct'
                    GROUP BY c.id, c.created_at
                    HAVING count(*) = 2
                ),
                ranked AS (
                    SELECT id, key, row_number() OVER (PARTITION BY key ORDER BY created_at, id) AS rn
                    FROM pairs
                )
                UPDATE conversations c
                SET direct_key = r.key
                FROM ranked r
                WHERE c.id = r.id AND r.rn = 1;
                """);

            migrationBuilder.CreateIndex(
                name: "ux_enrollments_user_id_active",
                table: "enrollments",
                column: "user_id",
                unique: true,
                filter: "ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_conversations_direct_key",
                table: "conversations",
                column: "direct_key",
                unique: true,
                filter: "direct_key IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_enrollments_user_id_active",
                table: "enrollments");

            migrationBuilder.DropIndex(
                name: "ix_conversations_direct_key",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "direct_key",
                table: "conversations");

            migrationBuilder.CreateIndex(
                name: "ix_enrollments_user_id",
                table: "enrollments",
                column: "user_id");
        }
    }
}
