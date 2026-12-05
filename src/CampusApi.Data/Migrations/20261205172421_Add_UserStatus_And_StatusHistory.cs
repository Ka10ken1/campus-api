using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_UserStatus_And_StatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "status_id",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "user_statuses",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_statuses", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_status_histories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status_id = table.Column<int>(type: "integer", nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_status_histories", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_status_histories_user_statuses_status_id",
                        column: x => x.status_id,
                        principalTable: "user_statuses",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_status_histories_users_changed_by_user_id",
                        column: x => x.changed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_user_status_histories_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "user_statuses",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Active" },
                    { 2, "Deactivated" },
                    { 3, "Suspended" },
                    { 4, "PendingDeletion" },
                    { 5, "Erased" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_status_id",
                table: "users",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_status_histories_changed_by_user_id",
                table: "user_status_histories",
                column: "changed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_status_histories_status_id",
                table: "user_status_histories",
                column: "status_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_status_histories_user_id_created_at",
                table: "user_status_histories",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_users_user_statuses_status_id",
                table: "users",
                column: "status_id",
                principalTable: "user_statuses",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                UPDATE users SET status_id = CASE
                    WHEN erased_at IS NOT NULL THEN 5
                    WHEN deleted_on IS NOT NULL THEN 4
                    WHEN suspended_at IS NOT NULL THEN 3
                    WHEN is_deactivated THEN 2
                    ELSE 1
                END;
                """);

            migrationBuilder.Sql(
                """
                INSERT INTO user_status_histories (user_id, status_id, created_at)
                SELECT id, 1, created_at FROM users
                UNION ALL
                SELECT id, 3, suspended_at FROM users WHERE suspended_at IS NOT NULL
                UNION ALL
                SELECT id, 4, deleted_on FROM users WHERE deleted_on IS NOT NULL
                UNION ALL
                SELECT id, 5, erased_at FROM users WHERE erased_at IS NOT NULL
                UNION ALL
                SELECT id, 2, now() FROM users WHERE status_id = 2;
                """);

            migrationBuilder.DropIndex(
                name: "ix_users_deleted_on",
                table: "users");

            migrationBuilder.DropColumn(
                name: "deleted_on",
                table: "users");

            migrationBuilder.DropColumn(
                name: "erased_at",
                table: "users");

            migrationBuilder.DropColumn(
                name: "is_deactivated",
                table: "users");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                table: "users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_on",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "erased_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_deactivated",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suspended_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE users u SET
                    is_deactivated = u.status_id <> 1,
                    suspended_at = CASE
                        WHEN u.status_id = 3 OR (u.status_id IN (4, 5) AND (
                            SELECT h.status_id FROM user_status_histories h
                            WHERE h.user_id = u.id AND h.status_id NOT IN (4, 5)
                            ORDER BY h.created_at DESC LIMIT 1) = 3)
                        THEN (SELECT max(h.created_at) FROM user_status_histories h WHERE h.user_id = u.id AND h.status_id = 3)
                    END,
                    deleted_on = CASE
                        WHEN u.status_id IN (4, 5)
                        THEN (SELECT max(h.created_at) FROM user_status_histories h WHERE h.user_id = u.id AND h.status_id = 4)
                    END,
                    erased_at = CASE
                        WHEN u.status_id = 5
                        THEN (SELECT max(h.created_at) FROM user_status_histories h WHERE h.user_id = u.id AND h.status_id = 5)
                    END;
                """);

            migrationBuilder.DropForeignKey(
                name: "fk_users_user_statuses_status_id",
                table: "users");

            migrationBuilder.DropTable(
                name: "user_status_histories");

            migrationBuilder.DropTable(
                name: "user_statuses");

            migrationBuilder.DropIndex(
                name: "ix_users_status_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "status_id",
                table: "users");

            migrationBuilder.CreateIndex(
                name: "ix_users_deleted_on",
                table: "users",
                column: "deleted_on",
                filter: "deleted_on IS NOT NULL AND erased_at IS NULL");
        }
    }
}
