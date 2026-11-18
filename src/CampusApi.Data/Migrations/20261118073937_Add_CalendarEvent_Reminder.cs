using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_CalendarEvent_Reminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "remind_at",
                table: "calendar_events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "reminder_sent_at",
                table: "calendar_events",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_calendar_events_remind_at",
                table: "calendar_events",
                column: "remind_at",
                filter: "remind_at IS NOT NULL AND reminder_sent_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_calendar_events_remind_at",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "remind_at",
                table: "calendar_events");

            migrationBuilder.DropColumn(
                name: "reminder_sent_at",
                table: "calendar_events");
        }
    }
}
