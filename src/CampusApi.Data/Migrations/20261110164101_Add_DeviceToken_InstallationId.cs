using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_DeviceToken_InstallationId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "installation_id",
                table: "device_tokens",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_device_tokens_installation_id",
                table: "device_tokens",
                column: "installation_id",
                unique: true,
                filter: "installation_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_device_tokens_installation_id",
                table: "device_tokens");

            migrationBuilder.DropColumn(
                name: "installation_id",
                table: "device_tokens");
        }
    }
}
