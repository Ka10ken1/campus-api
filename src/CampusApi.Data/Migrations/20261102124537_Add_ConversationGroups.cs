using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ConversationGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_id",
                table: "conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "conversations",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name",
                table: "conversations",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "type",
                table: "conversations",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Direct");

            migrationBuilder.AddColumn<string>(
                name: "role",
                table: "conversation_participants",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Member");

            migrationBuilder.CreateIndex(
                name: "ix_conversations_created_by_id",
                table: "conversations",
                column: "created_by_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations",
                sql: "type <> 'Group' OR name IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_conversations_users_created_by_id",
                table: "conversations",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_conversations_users_created_by_id",
                table: "conversations");

            migrationBuilder.DropIndex(
                name: "ix_conversations_created_by_id",
                table: "conversations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "created_by_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "description",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "name",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "type",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "role",
                table: "conversation_participants");
        }
    }
}
