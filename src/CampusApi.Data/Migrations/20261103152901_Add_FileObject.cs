using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_FileObject : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "file_storage");

            migrationBuilder.AddColumn<Guid>(
                name: "avatar_file_id",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "media_store_id",
                table: "users",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.CreateTable(
                name: "buckets",
                schema: "file_storage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    max_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    allowed_content_types = table.Column<List<string>>(type: "text[]", nullable: false),
                    is_public = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_buckets", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "file_objects",
                schema: "file_storage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bucket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    media_store_id = table.Column<Guid>(type: "uuid", nullable: false),
                    storage_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    content_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    width = table.Column<int>(type: "integer", nullable: true),
                    height = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    created_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deleted_on = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_file_objects", x => x.id);
                    table.ForeignKey(
                        name: "fk_file_objects_file_buckets_bucket_id",
                        column: x => x.bucket_id,
                        principalSchema: "file_storage",
                        principalTable: "buckets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_file_objects_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_avatar_file_id",
                table: "users",
                column: "avatar_file_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_media_store_id",
                table: "users",
                column: "media_store_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_buckets_key",
                schema: "file_storage",
                table: "buckets",
                column: "key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_bucket_id_storage_key",
                schema: "file_storage",
                table: "file_objects",
                columns: new[] { "bucket_id", "storage_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_created_by_user_id",
                schema: "file_storage",
                table: "file_objects",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_media_store_id",
                schema: "file_storage",
                table: "file_objects",
                column: "media_store_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_objects_status_created_on",
                schema: "file_storage",
                table: "file_objects",
                columns: new[] { "status", "created_on" });

            migrationBuilder.AddForeignKey(
                name: "fk_users_file_objects_avatar_file_id",
                table: "users",
                column: "avatar_file_id",
                principalSchema: "file_storage",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_file_objects_avatar_file_id",
                table: "users");

            migrationBuilder.DropTable(
                name: "file_objects",
                schema: "file_storage");

            migrationBuilder.DropTable(
                name: "buckets",
                schema: "file_storage");

            migrationBuilder.DropIndex(
                name: "ix_users_avatar_file_id",
                table: "users");

            migrationBuilder.DropIndex(
                name: "ix_users_media_store_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "avatar_file_id",
                table: "users");

            migrationBuilder.DropColumn(
                name: "media_store_id",
                table: "users");
        }
    }
}
