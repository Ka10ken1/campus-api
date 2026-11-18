using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ChatFilesBucket : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "emoji",
                table: "message_reactions");

            migrationBuilder.AddColumn<Guid>(
                name: "attachment_file_id",
                table: "messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "reaction_id",
                table: "message_reactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "media_store_id",
                table: "conversations",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "photo_file_id",
                table: "conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "photo_url",
                table: "conversations",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "reactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reactions", x => x.id);
                });

            migrationBuilder.InsertData(
                schema: "file_storage",
                table: "buckets",
                columns: new[] { "id", "allowed_content_types", "is_public", "key", "max_size_bytes" },
                values: new object[] { new Guid("40000000-0000-0000-0000-000000000002"), new List<string> { "image/jpeg", "image/png", "image/webp", "application/pdf" }, false, "chat-files", 15728640L });

            migrationBuilder.InsertData(
                table: "reactions",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Like" },
                    { 2, "Love" },
                    { 3, "Laugh" },
                    { 4, "Wow" },
                    { 5, "Sad" },
                    { 6, "Thanks" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_messages_attachment_file_id",
                table: "messages",
                column: "attachment_file_id",
                unique: true,
                filter: "attachment_file_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_message_reactions_reaction_id",
                table: "message_reactions",
                column: "reaction_id");

            migrationBuilder.CreateIndex(
                name: "ix_conversations_media_store_id",
                table: "conversations",
                column: "media_store_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_conversations_photo_file_id",
                table: "conversations",
                column: "photo_file_id");

            migrationBuilder.AddForeignKey(
                name: "fk_conversations_file_objects_photo_file_id",
                table: "conversations",
                column: "photo_file_id",
                principalSchema: "file_storage",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_message_reactions_reactions_reaction_id",
                table: "message_reactions",
                column: "reaction_id",
                principalTable: "reactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_messages_file_objects_attachment_file_id",
                table: "messages",
                column: "attachment_file_id",
                principalSchema: "file_storage",
                principalTable: "file_objects",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_conversations_file_objects_photo_file_id",
                table: "conversations");

            migrationBuilder.DropForeignKey(
                name: "fk_message_reactions_reactions_reaction_id",
                table: "message_reactions");

            migrationBuilder.DropForeignKey(
                name: "fk_messages_file_objects_attachment_file_id",
                table: "messages");

            migrationBuilder.DropTable(
                name: "reactions");

            migrationBuilder.DropIndex(
                name: "ix_messages_attachment_file_id",
                table: "messages");

            migrationBuilder.DropIndex(
                name: "ix_message_reactions_reaction_id",
                table: "message_reactions");

            migrationBuilder.DropIndex(
                name: "ix_conversations_media_store_id",
                table: "conversations");

            migrationBuilder.DropIndex(
                name: "ix_conversations_photo_file_id",
                table: "conversations");

            migrationBuilder.DeleteData(
                schema: "file_storage",
                table: "buckets",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000002"));

            migrationBuilder.DropColumn(
                name: "attachment_file_id",
                table: "messages");

            migrationBuilder.DropColumn(
                name: "reaction_id",
                table: "message_reactions");

            migrationBuilder.DropColumn(
                name: "media_store_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "photo_file_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "photo_url",
                table: "conversations");

            migrationBuilder.AddColumn<string>(
                name: "emoji",
                table: "message_reactions",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");
        }
    }
}
