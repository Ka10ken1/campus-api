using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_ConnectionRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "connection_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    requester_id = table.Column<Guid>(type: "uuid", nullable: false),
                    receiver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    responded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_connection_requests", x => x.id);
                    table.CheckConstraint("ck_connection_requests_not_self", "requester_id <> receiver_id");
                    table.ForeignKey(
                        name: "fk_connection_requests_users_receiver_id",
                        column: x => x.receiver_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_connection_requests_users_requester_id",
                        column: x => x.requester_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_connection_requests_receiver_id_status",
                table: "connection_requests",
                columns: new[] { "receiver_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_connection_requests_requester_id_receiver_id",
                table: "connection_requests",
                columns: new[] { "requester_id", "receiver_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_connection_requests_requester_id_status",
                table: "connection_requests",
                columns: new[] { "requester_id", "status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "connection_requests");
        }
    }
}
