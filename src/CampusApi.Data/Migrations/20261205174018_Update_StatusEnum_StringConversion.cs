using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class Update_StatusEnum_StringConversion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.DropIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails");

            migrationBuilder.DropCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations");

            migrationBuilder.RenameColumn(
                name: "deleted_on",
                table: "university_emails",
                newName: "deleted_at");

            migrationBuilder.RenameColumn(
                name: "deleted_on",
                schema: "file_storage",
                table: "file_objects",
                newName: "deleted_at");

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN role DROP DEFAULT,
                    ALTER COLUMN role TYPE integer USING CASE role WHEN 'User' THEN 1 WHEN 'Admin' THEN 2 END,
                    ALTER COLUMN role SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN profile_visibility DROP DEFAULT,
                    ALTER COLUMN profile_visibility TYPE integer USING CASE profile_visibility WHEN 'Everyone' THEN 1 WHEN 'SameUniversity' THEN 2 WHEN 'Nobody' THEN 3 END,
                    ALTER COLUMN profile_visibility SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN message_permission DROP DEFAULT,
                    ALTER COLUMN message_permission TYPE integer USING CASE message_permission WHEN 'Everyone' THEN 1 WHEN 'SameUniversity' THEN 2 WHEN 'Nobody' THEN 3 END,
                    ALTER COLUMN message_permission SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_skills
                    ALTER COLUMN kind TYPE integer USING CASE kind WHEN 'Teach' THEN 1 WHEN 'Learn' THEN 2 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_reports
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE integer USING CASE status WHEN 'Open' THEN 1 WHEN 'ActionTaken' THEN 2 WHEN 'Dismissed' THEN 3 END,
                    ALTER COLUMN status SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_reports
                    ALTER COLUMN reason TYPE integer USING CASE reason WHEN 'Spam' THEN 1 WHEN 'Harassment' THEN 2 WHEN 'InappropriateContent' THEN 3 WHEN 'Impersonation' THEN 4 WHEN 'Other' THEN 5 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE study_session_participants
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE integer USING CASE status WHEN 'Going' THEN 1 WHEN 'Maybe' THEN 2 WHEN 'Declined' THEN 3 WHEN 'Invited' THEN 4 END,
                    ALTER COLUMN status SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE file_storage.file_objects
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE integer USING CASE status WHEN 'Pending' THEN 1 WHEN 'Ready' THEN 2 WHEN 'Deleted' THEN 3 END,
                    ALTER COLUMN status SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE external_logins
                    ALTER COLUMN provider TYPE integer USING CASE provider WHEN 'Google' THEN 1 WHEN 'Microsoft' THEN 2 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE enrollments
                    ALTER COLUMN degree_level TYPE integer USING CASE degree_level WHEN 'Bachelor' THEN 1 WHEN 'Master' THEN 2 WHEN 'PhD' THEN 3 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE device_tokens
                    ALTER COLUMN platform TYPE integer USING CASE platform WHEN 'Android' THEN 1 WHEN 'Ios' THEN 2 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE conversations
                    ALTER COLUMN type DROP DEFAULT,
                    ALTER COLUMN type TYPE integer USING CASE type WHEN 'Direct' THEN 1 WHEN 'Group' THEN 2 END,
                    ALTER COLUMN type SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE conversation_participants
                    ALTER COLUMN role DROP DEFAULT,
                    ALTER COLUMN role TYPE integer USING CASE role WHEN 'Member' THEN 1 WHEN 'Owner' THEN 2 END,
                    ALTER COLUMN role SET DEFAULT 1;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE connection_requests
                    ALTER COLUMN status TYPE integer USING CASE status WHEN 'Pending' THEN 1 WHEN 'Accepted' THEN 2 WHEN 'Declined' THEN 3 WHEN 'Cancelled' THEN 4 END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE admin_actions
                    ALTER COLUMN type TYPE integer USING CASE type WHEN 'ResolveReport' THEN 1 WHEN 'SuspendUser' THEN 2 WHEN 'UnsuspendUser' THEN 3 WHEN 'UpdateServiceTierLimit' THEN 4 WHEN 'GrantServiceTier' THEN 5 WHEN 'RevokeServiceTier' THEN 6 END;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true,
                filter: "verified_at IS NOT NULL AND deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails",
                columns: new[] { "user_id", "normalized_email" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations",
                sql: "type <> 2 OR name IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails");

            migrationBuilder.DropIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails");

            migrationBuilder.DropCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                table: "university_emails",
                newName: "deleted_on");

            migrationBuilder.RenameColumn(
                name: "deleted_at",
                schema: "file_storage",
                table: "file_objects",
                newName: "deleted_on");

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN role DROP DEFAULT,
                    ALTER COLUMN role TYPE character varying(20) USING CASE role WHEN 1 THEN 'User' WHEN 2 THEN 'Admin' END,
                    ALTER COLUMN role SET DEFAULT 'User';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN profile_visibility DROP DEFAULT,
                    ALTER COLUMN profile_visibility TYPE character varying(20) USING CASE profile_visibility WHEN 1 THEN 'Everyone' WHEN 2 THEN 'SameUniversity' WHEN 3 THEN 'Nobody' END,
                    ALTER COLUMN profile_visibility SET DEFAULT 'Everyone';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE users
                    ALTER COLUMN message_permission DROP DEFAULT,
                    ALTER COLUMN message_permission TYPE character varying(20) USING CASE message_permission WHEN 1 THEN 'Everyone' WHEN 2 THEN 'SameUniversity' WHEN 3 THEN 'Nobody' END,
                    ALTER COLUMN message_permission SET DEFAULT 'Everyone';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_skills
                    ALTER COLUMN kind TYPE character varying(20) USING CASE kind WHEN 1 THEN 'Teach' WHEN 2 THEN 'Learn' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_reports
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE character varying(20) USING CASE status WHEN 1 THEN 'Open' WHEN 2 THEN 'ActionTaken' WHEN 3 THEN 'Dismissed' END,
                    ALTER COLUMN status SET DEFAULT 'Open';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE user_reports
                    ALTER COLUMN reason TYPE character varying(30) USING CASE reason WHEN 1 THEN 'Spam' WHEN 2 THEN 'Harassment' WHEN 3 THEN 'InappropriateContent' WHEN 4 THEN 'Impersonation' WHEN 5 THEN 'Other' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE study_session_participants
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE character varying(20) USING CASE status WHEN 1 THEN 'Going' WHEN 2 THEN 'Maybe' WHEN 3 THEN 'Declined' WHEN 4 THEN 'Invited' END,
                    ALTER COLUMN status SET DEFAULT 'Going';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE file_storage.file_objects
                    ALTER COLUMN status DROP DEFAULT,
                    ALTER COLUMN status TYPE character varying(20) USING CASE status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Ready' WHEN 3 THEN 'Deleted' END,
                    ALTER COLUMN status SET DEFAULT 'Pending';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE external_logins
                    ALTER COLUMN provider TYPE character varying(20) USING CASE provider WHEN 1 THEN 'Google' WHEN 2 THEN 'Microsoft' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE enrollments
                    ALTER COLUMN degree_level TYPE character varying(20) USING CASE degree_level WHEN 1 THEN 'Bachelor' WHEN 2 THEN 'Master' WHEN 3 THEN 'PhD' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE device_tokens
                    ALTER COLUMN platform TYPE character varying(20) USING CASE platform WHEN 1 THEN 'Android' WHEN 2 THEN 'Ios' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE conversations
                    ALTER COLUMN type DROP DEFAULT,
                    ALTER COLUMN type TYPE character varying(20) USING CASE type WHEN 1 THEN 'Direct' WHEN 2 THEN 'Group' END,
                    ALTER COLUMN type SET DEFAULT 'Direct';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE conversation_participants
                    ALTER COLUMN role DROP DEFAULT,
                    ALTER COLUMN role TYPE character varying(20) USING CASE role WHEN 1 THEN 'Member' WHEN 2 THEN 'Owner' END,
                    ALTER COLUMN role SET DEFAULT 'Member';
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE connection_requests
                    ALTER COLUMN status TYPE character varying(20) USING CASE status WHEN 1 THEN 'Pending' WHEN 2 THEN 'Accepted' WHEN 3 THEN 'Declined' WHEN 4 THEN 'Cancelled' END;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE admin_actions
                    ALTER COLUMN type TYPE character varying(30) USING CASE type WHEN 1 THEN 'ResolveReport' WHEN 2 THEN 'SuspendUser' WHEN 3 THEN 'UnsuspendUser' WHEN 4 THEN 'UpdateServiceTierLimit' WHEN 5 THEN 'GrantServiceTier' WHEN 6 THEN 'RevokeServiceTier' END;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_normalized_email",
                table: "university_emails",
                column: "normalized_email",
                unique: true,
                filter: "verified_at IS NOT NULL AND deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_university_emails_user_id_normalized_email",
                table: "university_emails",
                columns: new[] { "user_id", "normalized_email" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_conversations_group_has_name",
                table: "conversations",
                sql: "type <> 'Group' OR name IS NOT NULL");
        }
    }
}
