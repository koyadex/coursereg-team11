using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseReg.Modules.Identity.Infrastructure.Migrations;

/// <inheritdoc />
public partial class CreateIdentitySchema : Migration
{
    private static readonly string[] AuthSessionUserRevokedColumns = ["user_id", "revoked_at_utc"];
    private static readonly string[] StudentAccountFacultyCodeColumns = ["faculty_id", "student_code"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "user_account",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                login_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                normalized_login_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                full_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                password_hash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                is_locked = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                locked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_account", x => x.user_id);
                table.CheckConstraint("CK_user_account_full_name_not_blank", "btrim(full_name) <> ''");
                table.CheckConstraint("CK_user_account_lock_consistency", "(is_locked = false AND locked_at_utc IS NULL) OR (is_locked = true AND locked_at_utc IS NOT NULL)");
                table.CheckConstraint("CK_user_account_login_id_not_blank", "btrim(login_id) <> ''");
                table.CheckConstraint("CK_user_account_normalized_login_id_not_blank", "btrim(normalized_login_id) <> ''");
                table.CheckConstraint("CK_user_account_password_hash_argon2id", "password_hash LIKE '$argon2id$%'");
                table.CheckConstraint("CK_user_account_role", "role IN ('Student', 'FacultyAdmin', 'SystemAdmin')");
            });

        migrationBuilder.CreateTable(
            name: "admin_account",
            columns: table => new
            {
                admin_id = table.Column<Guid>(type: "uuid", nullable: false),
                login_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                faculty_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_admin_account", x => x.admin_id);
                table.CheckConstraint("CK_admin_account_faculty_scope", "(role = 'FacultyAdmin' AND faculty_id IS NOT NULL) OR (role = 'SystemAdmin' AND faculty_id IS NULL)");
                table.CheckConstraint("CK_admin_account_login_id_not_blank", "btrim(login_id) <> ''");
                table.CheckConstraint("CK_admin_account_role", "role IN ('FacultyAdmin', 'SystemAdmin')");
                table.ForeignKey(
                    name: "FK_admin_account_user_account_admin_id",
                    column: x => x.admin_id,
                    principalTable: "user_account",
                    principalColumn: "user_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "auth_session",
            columns: table => new
            {
                session_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_used_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                idle_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                absolute_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                revoked_reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_auth_session", x => x.session_id);
                table.CheckConstraint("CK_auth_session_expiry_order", "idle_expires_at_utc <= absolute_expires_at_utc AND idle_expires_at_utc >= created_at_utc AND absolute_expires_at_utc > created_at_utc");
                table.CheckConstraint("CK_auth_session_last_used_order", "last_used_at_utc >= created_at_utc");
                table.CheckConstraint("CK_auth_session_revoke_consistency", "(revoked_at_utc IS NULL AND revoked_reason IS NULL) OR (revoked_at_utc IS NOT NULL AND btrim(revoked_reason) <> '')");
                table.ForeignKey(
                    name: "FK_auth_session_user_account_user_id",
                    column: x => x.user_id,
                    principalTable: "user_account",
                    principalColumn: "user_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "student_account",
            columns: table => new
            {
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                faculty_id = table.Column<Guid>(type: "uuid", nullable: false),
                major_id = table.Column<Guid>(type: "uuid", nullable: false),
                cohort_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_student_account", x => x.student_id);
                table.CheckConstraint("CK_student_account_student_code_not_blank", "btrim(student_code) <> ''");
                table.ForeignKey(
                    name: "FK_student_account_user_account_student_id",
                    column: x => x.student_id,
                    principalTable: "user_account",
                    principalColumn: "user_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "refresh_token",
            columns: table => new
            {
                refresh_token_id = table.Column<Guid>(type: "uuid", nullable: false),
                session_id = table.Column<Guid>(type: "uuid", nullable: false),
                token_digest = table.Column<string>(type: "character(64)", maxLength: 64, nullable: false),
                issued_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                consumed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_refresh_token", x => x.refresh_token_id);
                table.CheckConstraint("CK_refresh_token_consumed_consistency", "(consumed_at_utc IS NULL AND replaced_by_token_id IS NULL) OR (consumed_at_utc IS NOT NULL)");
                table.CheckConstraint("CK_refresh_token_digest_hex", "token_digest ~ '^[0-9a-f]{64}$'");
                table.CheckConstraint("CK_refresh_token_digest_length", "length(token_digest) = 64");
                table.CheckConstraint("CK_refresh_token_expiry_order", "expires_at_utc > issued_at_utc");
                table.ForeignKey(
                    name: "FK_refresh_token_auth_session_session_id",
                    column: x => x.session_id,
                    principalTable: "auth_session",
                    principalColumn: "session_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "UQ_admin_account_login_id",
            table: "admin_account",
            column: "login_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_auth_session_absolute_expires_at_utc",
            table: "auth_session",
            column: "absolute_expires_at_utc");

        migrationBuilder.CreateIndex(
            name: "IX_auth_session_user_id",
            table: "auth_session",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "IX_auth_session_user_id_revoked_at_utc",
            table: "auth_session",
            columns: AuthSessionUserRevokedColumns);

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_expires_at_utc",
            table: "refresh_token",
            column: "expires_at_utc");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_session_id",
            table: "refresh_token",
            column: "session_id");

        migrationBuilder.CreateIndex(
            name: "UQ_refresh_token_token_digest",
            table: "refresh_token",
            column: "token_digest",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_student_account_faculty_id_student_code",
            table: "student_account",
            columns: StudentAccountFacultyCodeColumns);

        migrationBuilder.CreateIndex(
            name: "UQ_student_account_student_code",
            table: "student_account",
            column: "student_code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UQ_user_account_normalized_login_id",
            table: "user_account",
            column: "normalized_login_id",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "admin_account");

        migrationBuilder.DropTable(
            name: "refresh_token");

        migrationBuilder.DropTable(
            name: "student_account");

        migrationBuilder.DropTable(
            name: "auth_session");

        migrationBuilder.DropTable(
            name: "user_account");
    }
}
