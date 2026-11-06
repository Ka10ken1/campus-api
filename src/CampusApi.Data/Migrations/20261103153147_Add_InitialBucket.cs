using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_InitialBucket : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "file_storage",
                table: "buckets",
                columns: new[] { "id", "allowed_content_types", "is_public", "key", "max_size_bytes" },
                values: new object[]
                {
                    new Guid("40000000-0000-0000-0000-000000000001"),
                    new[] { "image/jpeg", "image/png", "image/webp" },
                    true,
                    "avatars",
                    5242880L
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "file_storage",
                table: "buckets",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000001"));
        }
    }
}
