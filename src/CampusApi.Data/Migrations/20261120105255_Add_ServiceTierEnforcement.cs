using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ServiceTierEnforcement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "target_user_id",
                table: "admin_actions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.UpdateData(
                schema: "service_tiers",
                table: "features",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "description", "name" },
                values: new object[] { "Largest file you can upload, in bytes.", "Upload size" });

            migrationBuilder.Sql("UPDATE file_storage.buckets SET max_size_bytes = 52428800 WHERE key = 'chat-files';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "target_user_id",
                table: "admin_actions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.UpdateData(
                schema: "service_tiers",
                table: "features",
                keyColumn: "id",
                keyValue: 3,
                columns: new[] { "description", "name" },
                values: new object[] { "Largest file you can send in a chat, in bytes.", "Chat attachment size" });

            migrationBuilder.Sql("UPDATE file_storage.buckets SET max_size_bytes = 15728640 WHERE key = 'chat-files';");
        }
    }
}
