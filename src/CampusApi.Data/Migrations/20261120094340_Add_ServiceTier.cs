using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ServiceTier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_admin_actions_users_admin_id",
                table: "admin_actions");

            migrationBuilder.DropForeignKey(
                name: "fk_connection_requests_users_receiver_id",
                table: "connection_requests");

            migrationBuilder.DropForeignKey(
                name: "fk_connection_requests_users_requester_id",
                table: "connection_requests");

            migrationBuilder.DropForeignKey(
                name: "fk_conversations_users_created_by_id",
                table: "conversations");

            migrationBuilder.DropForeignKey(
                name: "fk_messages_users_sender_id",
                table: "messages");

            migrationBuilder.DropForeignKey(
                name: "fk_study_sessions_users_created_by_id",
                table: "study_sessions");

            migrationBuilder.DropForeignKey(
                name: "fk_user_reports_users_reporter_id",
                table: "user_reports");

            migrationBuilder.DropForeignKey(
                name: "fk_user_reports_users_reviewed_by_id",
                table: "user_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_reports_not_self",
                table: "user_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_connection_requests_not_self",
                table: "connection_requests");

            migrationBuilder.EnsureSchema(
                name: "service_tiers");

            migrationBuilder.RenameColumn(
                name: "reviewed_by_id",
                table: "user_reports",
                newName: "reviewed_by_user_id");

            migrationBuilder.RenameColumn(
                name: "reporter_id",
                table: "user_reports",
                newName: "reporter_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_user_reports_reviewed_by_id",
                table: "user_reports",
                newName: "ix_user_reports_reviewed_by_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_user_reports_reporter_id",
                table: "user_reports",
                newName: "ix_user_reports_reporter_user_id");

            migrationBuilder.RenameColumn(
                name: "created_by_id",
                table: "study_sessions",
                newName: "created_by_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_study_sessions_created_by_id",
                table: "study_sessions",
                newName: "ix_study_sessions_created_by_user_id");

            migrationBuilder.RenameColumn(
                name: "sender_id",
                table: "messages",
                newName: "sender_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_messages_sender_id",
                table: "messages",
                newName: "ix_messages_sender_user_id");

            migrationBuilder.RenameColumn(
                name: "created_by_id",
                table: "conversations",
                newName: "created_by_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_conversations_created_by_id",
                table: "conversations",
                newName: "ix_conversations_created_by_user_id");

            migrationBuilder.RenameColumn(
                name: "requester_id",
                table: "connection_requests",
                newName: "requester_user_id");

            migrationBuilder.RenameColumn(
                name: "receiver_id",
                table: "connection_requests",
                newName: "receiver_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_requester_id_status",
                table: "connection_requests",
                newName: "ix_connection_requests_requester_user_id_status");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_requester_id_receiver_id",
                table: "connection_requests",
                newName: "ix_connection_requests_requester_user_id_receiver_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_receiver_id_status",
                table: "connection_requests",
                newName: "ix_connection_requests_receiver_user_id_status");

            migrationBuilder.RenameColumn(
                name: "admin_id",
                table: "admin_actions",
                newName: "admin_user_id");

            migrationBuilder.RenameIndex(
                name: "ix_admin_actions_admin_id_created_at",
                table: "admin_actions",
                newName: "ix_admin_actions_admin_user_id_created_at");

            migrationBuilder.AlterColumn<string>(
                name: "pair_key",
                table: "connection_requests",
                type: "text",
                nullable: true,
                computedColumnSql: "least(requester_user_id, receiver_user_id)::text || ':' || greatest(requester_user_id, receiver_user_id)::text",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "least(requester_id, receiver_id)::text || ':' || greatest(requester_id, receiver_id)::text",
                oldStored: true);

            migrationBuilder.CreateTable(
                name: "features",
                schema: "service_tiers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    period = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_features", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "service_tiers",
                schema: "service_tiers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_tiers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "feature_usages",
                schema: "service_tiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    feature_id = table.Column<int>(type: "integer", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_feature_usages", x => x.id);
                    table.ForeignKey(
                        name: "fk_feature_usages_features_feature_id",
                        column: x => x.feature_id,
                        principalSchema: "service_tiers",
                        principalTable: "features",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_feature_usages_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "service_tier_grants",
                schema: "service_tiers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_tier_id = table.Column<int>(type: "integer", nullable: false),
                    source = table.Column<int>(type: "integer", nullable: false),
                    starts_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    granted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_tier_grants", x => x.id);
                    table.CheckConstraint("ck_service_tier_grants_ends_after_starts", "ends_at IS NULL OR ends_at > starts_at");
                    table.ForeignKey(
                        name: "fk_service_tier_grants_service_tiers_service_tier_id",
                        column: x => x.service_tier_id,
                        principalSchema: "service_tiers",
                        principalTable: "service_tiers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_tier_grants_users_granted_by_user_id",
                        column: x => x.granted_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_tier_grants_users_revoked_by_user_id",
                        column: x => x.revoked_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_tier_grants_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "service_tier_limits",
                schema: "service_tiers",
                columns: table => new
                {
                    service_tier_id = table.Column<int>(type: "integer", nullable: false),
                    feature_id = table.Column<int>(type: "integer", nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    limit = table.Column<long>(type: "bigint", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_tier_limits", x => new { x.service_tier_id, x.feature_id });
                    table.CheckConstraint("ck_service_tier_limits_limit_not_negative", "\"limit\" IS NULL OR \"limit\" >= 0");
                    table.ForeignKey(
                        name: "fk_service_tier_limits_features_feature_id",
                        column: x => x.feature_id,
                        principalSchema: "service_tiers",
                        principalTable: "features",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_service_tier_limits_service_tiers_service_tier_id",
                        column: x => x.service_tier_id,
                        principalSchema: "service_tiers",
                        principalTable: "service_tiers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_service_tier_limits_users_updated_by_user_id",
                        column: x => x.updated_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                schema: "service_tiers",
                table: "features",
                columns: new[] { "id", "description", "kind", "name", "period" },
                values: new object[,]
                {
                    { 1, "Find students at universities other than your own and those nearby.", 1, "Cross-university discovery", 1 },
                    { 2, "Connection requests you can send in 24 hours.", 2, "Connection requests", 2 },
                    { 3, "Largest file you can send in a chat, in bytes.", 4, "Chat attachment size", 1 },
                    { 4, "Study plans you can have active at the same time.", 3, "Active study plans", 1 },
                    { 5, "AI helper requests per calendar month.", 2, "AI helper requests", 3 }
                });

            migrationBuilder.InsertData(
                schema: "service_tiers",
                table: "service_tiers",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Free" },
                    { 2, "Pro" }
                });

            migrationBuilder.InsertData(
                schema: "service_tiers",
                table: "service_tier_limits",
                columns: new[] { "feature_id", "service_tier_id", "is_enabled", "limit", "updated_at", "updated_by_user_id" },
                values: new object[,]
                {
                    { 1, 1, false, null, null, null },
                    { 2, 1, true, 10L, null, null },
                    { 3, 1, true, 10485760L, null, null },
                    { 4, 1, true, 1L, null, null },
                    { 5, 1, true, 10L, null, null },
                    { 1, 2, true, null, null, null },
                    { 2, 2, true, 50L, null, null },
                    { 3, 2, true, 52428800L, null, null },
                    { 4, 2, true, null, null, null },
                    { 5, 2, true, 200L, null, null }
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_reports_not_self",
                table: "user_reports",
                sql: "reporter_user_id <> reported_user_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_connection_requests_not_self",
                table: "connection_requests",
                sql: "requester_user_id <> receiver_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_feature_usages_feature_id",
                schema: "service_tiers",
                table: "feature_usages",
                column: "feature_id");

            migrationBuilder.CreateIndex(
                name: "ix_feature_usages_occurred_at",
                schema: "service_tiers",
                table: "feature_usages",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "ix_feature_usages_user_id_feature_id_occurred_at",
                schema: "service_tiers",
                table: "feature_usages",
                columns: new[] { "user_id", "feature_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_grants_granted_by_user_id",
                schema: "service_tiers",
                table: "service_tier_grants",
                column: "granted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_grants_revoked_by_user_id",
                schema: "service_tiers",
                table: "service_tier_grants",
                column: "revoked_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_grants_service_tier_id",
                schema: "service_tiers",
                table: "service_tier_grants",
                column: "service_tier_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_grants_user_id_starts_at",
                schema: "service_tiers",
                table: "service_tier_grants",
                columns: new[] { "user_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_limits_feature_id",
                schema: "service_tiers",
                table: "service_tier_limits",
                column: "feature_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_tier_limits_updated_by_user_id",
                schema: "service_tiers",
                table: "service_tier_limits",
                column: "updated_by_user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_admin_actions_users_admin_user_id",
                table: "admin_actions",
                column: "admin_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_connection_requests_users_receiver_user_id",
                table: "connection_requests",
                column: "receiver_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_connection_requests_users_requester_user_id",
                table: "connection_requests",
                column: "requester_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_conversations_users_created_by_user_id",
                table: "conversations",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_messages_users_sender_user_id",
                table: "messages",
                column: "sender_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_study_sessions_users_created_by_user_id",
                table: "study_sessions",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_user_reports_users_reporter_user_id",
                table: "user_reports",
                column: "reporter_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_user_reports_users_reviewed_by_user_id",
                table: "user_reports",
                column: "reviewed_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_admin_actions_users_admin_user_id",
                table: "admin_actions");

            migrationBuilder.DropForeignKey(
                name: "fk_connection_requests_users_receiver_user_id",
                table: "connection_requests");

            migrationBuilder.DropForeignKey(
                name: "fk_connection_requests_users_requester_user_id",
                table: "connection_requests");

            migrationBuilder.DropForeignKey(
                name: "fk_conversations_users_created_by_user_id",
                table: "conversations");

            migrationBuilder.DropForeignKey(
                name: "fk_messages_users_sender_user_id",
                table: "messages");

            migrationBuilder.DropForeignKey(
                name: "fk_study_sessions_users_created_by_user_id",
                table: "study_sessions");

            migrationBuilder.DropForeignKey(
                name: "fk_user_reports_users_reporter_user_id",
                table: "user_reports");

            migrationBuilder.DropForeignKey(
                name: "fk_user_reports_users_reviewed_by_user_id",
                table: "user_reports");

            migrationBuilder.DropTable(
                name: "feature_usages",
                schema: "service_tiers");

            migrationBuilder.DropTable(
                name: "service_tier_grants",
                schema: "service_tiers");

            migrationBuilder.DropTable(
                name: "service_tier_limits",
                schema: "service_tiers");

            migrationBuilder.DropTable(
                name: "features",
                schema: "service_tiers");

            migrationBuilder.DropTable(
                name: "service_tiers",
                schema: "service_tiers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_reports_not_self",
                table: "user_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_connection_requests_not_self",
                table: "connection_requests");

            migrationBuilder.RenameColumn(
                name: "reviewed_by_user_id",
                table: "user_reports",
                newName: "reviewed_by_id");

            migrationBuilder.RenameColumn(
                name: "reporter_user_id",
                table: "user_reports",
                newName: "reporter_id");

            migrationBuilder.RenameIndex(
                name: "ix_user_reports_reviewed_by_user_id",
                table: "user_reports",
                newName: "ix_user_reports_reviewed_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_user_reports_reporter_user_id",
                table: "user_reports",
                newName: "ix_user_reports_reporter_id");

            migrationBuilder.RenameColumn(
                name: "created_by_user_id",
                table: "study_sessions",
                newName: "created_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_study_sessions_created_by_user_id",
                table: "study_sessions",
                newName: "ix_study_sessions_created_by_id");

            migrationBuilder.RenameColumn(
                name: "sender_user_id",
                table: "messages",
                newName: "sender_id");

            migrationBuilder.RenameIndex(
                name: "ix_messages_sender_user_id",
                table: "messages",
                newName: "ix_messages_sender_id");

            migrationBuilder.RenameColumn(
                name: "created_by_user_id",
                table: "conversations",
                newName: "created_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_conversations_created_by_user_id",
                table: "conversations",
                newName: "ix_conversations_created_by_id");

            migrationBuilder.RenameColumn(
                name: "requester_user_id",
                table: "connection_requests",
                newName: "requester_id");

            migrationBuilder.RenameColumn(
                name: "receiver_user_id",
                table: "connection_requests",
                newName: "receiver_id");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_requester_user_id_status",
                table: "connection_requests",
                newName: "ix_connection_requests_requester_id_status");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_requester_user_id_receiver_user_id",
                table: "connection_requests",
                newName: "ix_connection_requests_requester_id_receiver_id");

            migrationBuilder.RenameIndex(
                name: "ix_connection_requests_receiver_user_id_status",
                table: "connection_requests",
                newName: "ix_connection_requests_receiver_id_status");

            migrationBuilder.RenameColumn(
                name: "admin_user_id",
                table: "admin_actions",
                newName: "admin_id");

            migrationBuilder.RenameIndex(
                name: "ix_admin_actions_admin_user_id_created_at",
                table: "admin_actions",
                newName: "ix_admin_actions_admin_id_created_at");

            migrationBuilder.AlterColumn<string>(
                name: "pair_key",
                table: "connection_requests",
                type: "text",
                nullable: true,
                computedColumnSql: "least(requester_id, receiver_id)::text || ':' || greatest(requester_id, receiver_id)::text",
                stored: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true,
                oldComputedColumnSql: "least(requester_user_id, receiver_user_id)::text || ':' || greatest(requester_user_id, receiver_user_id)::text",
                oldStored: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_reports_not_self",
                table: "user_reports",
                sql: "reporter_id <> reported_user_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_connection_requests_not_self",
                table: "connection_requests",
                sql: "requester_id <> receiver_id");

            migrationBuilder.AddForeignKey(
                name: "fk_admin_actions_users_admin_id",
                table: "admin_actions",
                column: "admin_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_connection_requests_users_receiver_id",
                table: "connection_requests",
                column: "receiver_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_connection_requests_users_requester_id",
                table: "connection_requests",
                column: "requester_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_conversations_users_created_by_id",
                table: "conversations",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_messages_users_sender_id",
                table: "messages",
                column: "sender_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_study_sessions_users_created_by_id",
                table: "study_sessions",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_user_reports_users_reporter_id",
                table: "user_reports",
                column: "reporter_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_user_reports_users_reviewed_by_id",
                table: "user_reports",
                column: "reviewed_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
