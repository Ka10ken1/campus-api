using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ConnectionRequest_UniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "pair_key",
                table: "connection_requests",
                type: "text",
                nullable: true,
                computedColumnSql: "least(requester_id, receiver_id)::text || ':' || greatest(requester_id, receiver_id)::text",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "ux_connection_requests_pair",
                table: "connection_requests",
                column: "pair_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_connection_requests_pair",
                table: "connection_requests");

            migrationBuilder.DropColumn(
                name: "pair_key",
                table: "connection_requests");
        }
    }
}
