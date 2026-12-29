using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseReg.Modules.Audit.Infrastructure.Migrations;

/// <inheritdoc />
public partial class CreateAdminAuditEvent : Migration
{
    private static readonly string[] TargetCreatedAtColumns =
    [
        "target_type",
            "target_id",
            "created_at_utc"
    ];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "admin_audit_event",
            columns: table => new
            {
                admin_audit_event_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                target_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                target_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                failure_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_admin_audit_event", x => x.admin_audit_event_id);
                table.CheckConstraint("CK_admin_audit_event_action_not_blank", "btrim(action) <> ''");
                table.CheckConstraint("CK_admin_audit_event_correlation_id_not_blank", "btrim(correlation_id) <> ''");
                table.CheckConstraint("CK_admin_audit_event_failure_code_consistency", "(outcome = 'Succeeded' AND failure_code IS NULL) OR (outcome = 'Failed')");
                table.CheckConstraint("CK_admin_audit_event_outcome", "outcome IN ('Succeeded', 'Failed')");
                table.CheckConstraint("CK_admin_audit_event_target_id_not_blank", "btrim(target_id) <> ''");
                table.CheckConstraint("CK_admin_audit_event_target_type_not_blank", "btrim(target_type) <> ''");
            });

        migrationBuilder.CreateIndex(
            name: "IX_admin_audit_event_created_at_utc",
            table: "admin_audit_event",
            column: "created_at_utc"
        );

        migrationBuilder.CreateIndex(
            name: "IX_admin_audit_event_target_type_target_id_created_at_utc",
            table: "admin_audit_event",
            columns: TargetCreatedAtColumns
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "admin_audit_event");
    }
}

