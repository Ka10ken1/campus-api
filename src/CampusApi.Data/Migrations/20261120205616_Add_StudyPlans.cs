using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Add_StudyPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "study_plans");

            migrationBuilder.CreateTable(
                name: "study_plans",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    exam_date = table.Column<DateOnly>(type: "date", nullable: true),
                    study_weekdays = table.Column<int>(type: "integer", nullable: false),
                    minutes_per_day = table.Column<int>(type: "integer", nullable: false),
                    time_zone_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reminder_time = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    next_reminder_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    archived_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plans", x => x.id);
                    table.CheckConstraint("ck_study_plans_exam_has_date", "kind <> 1 OR exam_date IS NOT NULL");
                    table.CheckConstraint("ck_study_plans_minutes_per_day", "minutes_per_day BETWEEN 5 AND 1440");
                    table.CheckConstraint("ck_study_plans_study_weekdays", "study_weekdays BETWEEN 1 AND 127");
                    table.ForeignKey(
                        name: "fk_study_plans_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_entries",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    studied_on = table.Column<DateOnly>(type: "date", nullable: false),
                    minutes = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_entries", x => x.id);
                    table.CheckConstraint("ck_study_plan_entries_minutes", "minutes BETWEEN 1 AND 1440");
                    table.ForeignKey(
                        name: "fk_study_plan_entries_study_plans_study_plan_id",
                        column: x => x.study_plan_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_topics",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    order_index = table.Column<int>(type: "integer", nullable: false),
                    confidence = table.Column<int>(type: "integer", nullable: false),
                    estimated_minutes = table.Column<int>(type: "integer", nullable: true),
                    last_studied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_topics", x => x.id);
                    table.CheckConstraint("ck_study_plan_topics_estimated_minutes", "estimated_minutes IS NULL OR estimated_minutes > 0");
                    table.ForeignKey(
                        name: "fk_study_plan_topics_study_plans_study_plan_id",
                        column: x => x.study_plan_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_entry_topics",
                schema: "study_plans",
                columns: table => new
                {
                    study_plan_entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_topic_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_entry_topics", x => new { x.study_plan_entry_id, x.study_plan_topic_id });
                    table.ForeignKey(
                        name: "fk_study_plan_entry_topics_study_plan_entries_study_plan_entry",
                        column: x => x.study_plan_entry_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_entries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_study_plan_entry_topics_study_plan_topics_study_plan_topic_",
                        column: x => x.study_plan_topic_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_questions",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    explanation = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    order_index = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_questions", x => x.id);
                    table.ForeignKey(
                        name: "fk_study_plan_questions_study_plan_topics_study_plan_topic_id",
                        column: x => x.study_plan_topic_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_topic_attachments",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_topic_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_study_plan_topic_attachments_file_objects_file_id",
                        column: x => x.file_id,
                        principalSchema: "file_storage",
                        principalTable: "file_objects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_study_plan_topic_attachments_study_plan_topics_study_plan_t",
                        column: x => x.study_plan_topic_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_question_answers",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_question_id = table.Column<Guid>(type: "uuid", nullable: false),
                    text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    is_correct = table.Column<bool>(type: "boolean", nullable: false),
                    order_index = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_question_answers", x => x.id);
                    table.CheckConstraint("ck_study_plan_question_answers_one_value", "num_nonnulls(text, file_id, url) = 1");
                    table.ForeignKey(
                        name: "fk_study_plan_question_answers_file_objects_file_id",
                        column: x => x.file_id,
                        principalSchema: "file_storage",
                        principalTable: "file_objects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_study_plan_question_answers_study_plan_questions_study_plan",
                        column: x => x.study_plan_question_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_question_attempts",
                schema: "study_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_question_id = table.Column<Guid>(type: "uuid", nullable: false),
                    response_text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    response_file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    response_url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    is_correct = table.Column<bool>(type: "boolean", nullable: false),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_question_attempts", x => x.id);
                    table.CheckConstraint("ck_study_plan_question_attempts_one_response", "num_nonnulls(response_text, response_file_id, response_url) <= 1");
                    table.ForeignKey(
                        name: "fk_study_plan_question_attempts_file_objects_response_file_id",
                        column: x => x.response_file_id,
                        principalSchema: "file_storage",
                        principalTable: "file_objects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_study_plan_question_attempts_study_plan_questions_study_pla",
                        column: x => x.study_plan_question_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_questions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "study_plan_question_attempt_answers",
                schema: "study_plans",
                columns: table => new
                {
                    study_plan_question_attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_plan_question_answer_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_study_plan_question_attempt_answers", x => new { x.study_plan_question_attempt_id, x.study_plan_question_answer_id });
                    table.ForeignKey(
                        name: "fk_study_plan_question_attempt_answers_study_plan_question_ans",
                        column: x => x.study_plan_question_answer_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_question_answers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_study_plan_question_attempt_answers_study_plan_question_att",
                        column: x => x.study_plan_question_attempt_id,
                        principalSchema: "study_plans",
                        principalTable: "study_plan_question_attempts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_entries_study_plan_id_studied_on",
                schema: "study_plans",
                table: "study_plan_entries",
                columns: new[] { "study_plan_id", "studied_on" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_entry_topics_study_plan_topic_id",
                schema: "study_plans",
                table: "study_plan_entry_topics",
                column: "study_plan_topic_id");

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_question_answers_file_id",
                schema: "study_plans",
                table: "study_plan_question_answers",
                column: "file_id",
                unique: true,
                filter: "file_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_question_answers_study_plan_question_id_order_in",
                schema: "study_plans",
                table: "study_plan_question_answers",
                columns: new[] { "study_plan_question_id", "order_index" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_question_attempt_answers_study_plan_question_ans",
                schema: "study_plans",
                table: "study_plan_question_attempt_answers",
                column: "study_plan_question_answer_id");

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_question_attempts_response_file_id",
                schema: "study_plans",
                table: "study_plan_question_attempts",
                column: "response_file_id",
                unique: true,
                filter: "response_file_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_question_attempts_study_plan_question_id_attempt",
                schema: "study_plans",
                table: "study_plan_question_attempts",
                columns: new[] { "study_plan_question_id", "attempted_at" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_questions_study_plan_topic_id_order_index",
                schema: "study_plans",
                table: "study_plan_questions",
                columns: new[] { "study_plan_topic_id", "order_index" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_topic_attachments_file_id",
                schema: "study_plans",
                table: "study_plan_topic_attachments",
                column: "file_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_topic_attachments_study_plan_topic_id_created_at",
                schema: "study_plans",
                table: "study_plan_topic_attachments",
                columns: new[] { "study_plan_topic_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plan_topics_study_plan_id_order_index",
                schema: "study_plans",
                table: "study_plan_topics",
                columns: new[] { "study_plan_id", "order_index" });

            migrationBuilder.CreateIndex(
                name: "ix_study_plans_next_reminder_at",
                schema: "study_plans",
                table: "study_plans",
                column: "next_reminder_at",
                filter: "next_reminder_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_study_plans_owner_user_id",
                schema: "study_plans",
                table: "study_plans",
                column: "owner_user_id",
                filter: "completed_at IS NULL AND archived_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_study_plans_owner_user_id_created_at",
                schema: "study_plans",
                table: "study_plans",
                columns: new[] { "owner_user_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "study_plan_entry_topics",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_question_attempt_answers",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_topic_attachments",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_entries",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_question_answers",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_question_attempts",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_questions",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plan_topics",
                schema: "study_plans");

            migrationBuilder.DropTable(
                name: "study_plans",
                schema: "study_plans");
        }
    }
}
