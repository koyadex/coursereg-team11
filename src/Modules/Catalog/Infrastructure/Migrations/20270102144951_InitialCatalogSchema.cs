using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CourseReg.Modules.Catalog.Infrastructure.Migrations;

/// <inheritdoc />
public partial class InitialCatalogSchema : Migration
{
    private static readonly string[] CoursePrerequisitePairColumns = ["course_identity_id", "prerequisite_course_id"];
    private static readonly string[] CourseScopeLookupColumns = ["scope_type", "scope_id", "term_course_offering_id"];
    private static readonly string[] CourseScopeUniqueColumns = ["term_course_offering_id", "scope_type", "scope_id"];
    private static readonly string[] FeeRateUniqueColumns = ["school_year_id", "source_version"];
    private static readonly string[] ImportBatchTermStatusColumns = ["term_id", "status"];
    private static readonly string[] ImportBatchTermVersionColumns = ["term_id", "source_version"];
    private static readonly string[] PassedCourseUniqueColumns = ["student_id", "course_identity_id", "term_id"];
    private static readonly string[] SectionOfferingCodeColumns = ["term_course_offering_id", "code"];
    private static readonly string[] SectionScheduleLookupColumns = ["section_id", "day_of_week", "start_time", "end_time"];
    private static readonly string[] OfferingTermCourseCodeColumns = ["term_id", "course_code"];
    private static readonly string[] OfferingTermCourseIdColumns = ["term_id", "course_identity_id"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "cohort",
            columns: table => new
            {
                cohort_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                entry_year = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_cohort", x => x.cohort_id);
                table.CheckConstraint("CK_cohort_code_not_blank", "btrim(code) <> ''");
                table.CheckConstraint("CK_cohort_entry_year_valid", "entry_year >= 1900 AND entry_year <= 2100");
                table.CheckConstraint("CK_cohort_name_not_blank", "btrim(name) <> ''");
            });

        migrationBuilder.CreateTable(
            name: "faculty",
            columns: table => new
            {
                faculty_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_faculty", x => x.faculty_id);
                table.CheckConstraint("CK_faculty_code_not_blank", "btrim(code) <> ''");
                table.CheckConstraint("CK_faculty_name_not_blank", "btrim(name) <> ''");
            });

        migrationBuilder.CreateTable(
            name: "l2_import_batch",
            columns: table => new
            {
                l2_import_batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false),
                source_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                checksum_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                validation_summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                activated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                rejected_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_l2_import_batch", x => x.l2_import_batch_id);
                table.CheckConstraint("CK_l2_import_batch_checksum_len", "char_length(checksum_sha256) = 64");
                table.CheckConstraint("CK_l2_import_batch_status", "status IN ('Staged', 'Active', 'Rejected')");
            });

        migrationBuilder.CreateTable(
            name: "course_identity",
            columns: table => new
            {
                course_identity_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                default_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                default_credits = table.Column<int>(type: "integer", nullable: false),
                managing_faculty_id = table.Column<Guid>(type: "uuid", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_course_identity", x => x.course_identity_id);
                table.CheckConstraint("CK_course_identity_code_not_blank", "btrim(code) <> ''");
                table.CheckConstraint("CK_course_identity_credits_positive", "default_credits > 0");
                table.ForeignKey(
                    name: "FK_course_identity_faculty_managing_faculty_id",
                    column: x => x.managing_faculty_id,
                    principalTable: "faculty",
                    principalColumn: "faculty_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "major",
            columns: table => new
            {
                major_id = table.Column<Guid>(type: "uuid", nullable: false),
                faculty_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_major", x => x.major_id);
                table.CheckConstraint("CK_major_code_not_blank", "btrim(code) <> ''");
                table.CheckConstraint("CK_major_name_not_blank", "btrim(name) <> ''");
                table.ForeignKey(
                    name: "FK_major_faculty_faculty_id",
                    column: x => x.faculty_id,
                    principalTable: "faculty",
                    principalColumn: "faculty_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "fee_rate",
            columns: table => new
            {
                fee_rate_id = table.Column<Guid>(type: "uuid", nullable: false),
                school_year_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount_per_credit_vnd = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                source_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                import_batch_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_fee_rate", x => x.fee_rate_id);
                table.CheckConstraint("CK_fee_rate_non_negative", "amount_per_credit_vnd >= 0");
                table.CheckConstraint("CK_fee_rate_source_version_not_blank", "btrim(source_version) <> ''");
                table.ForeignKey(
                    name: "FK_fee_rate_l2_import_batch_import_batch_id",
                    column: x => x.import_batch_id,
                    principalTable: "l2_import_batch",
                    principalColumn: "l2_import_batch_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "course_prerequisite",
            columns: table => new
            {
                course_prerequisite_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_identity_id = table.Column<Guid>(type: "uuid", nullable: false),
                prerequisite_course_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_course_prerequisite", x => x.course_prerequisite_id);
                table.CheckConstraint("CK_course_prerequisite_not_self", "course_identity_id <> prerequisite_course_id");
                table.ForeignKey(
                    name: "FK_course_prerequisite_course_identity_course_identity_id",
                    column: x => x.course_identity_id,
                    principalTable: "course_identity",
                    principalColumn: "course_identity_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_course_prerequisite_course_identity_prerequisite_course_id",
                    column: x => x.prerequisite_course_id,
                    principalTable: "course_identity",
                    principalColumn: "course_identity_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "passed_course",
            columns: table => new
            {
                passed_course_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_identity_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false),
                recorded_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_passed_course", x => x.passed_course_id);
                table.ForeignKey(
                    name: "FK_passed_course_course_identity_course_identity_id",
                    column: x => x.course_identity_id,
                    principalTable: "course_identity",
                    principalColumn: "course_identity_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "term_course_offering",
            columns: table => new
            {
                term_course_offering_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_identity_id = table.Column<Guid>(type: "uuid", nullable: false),
                course_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                course_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                credits = table.Column<int>(type: "integer", nullable: false),
                import_batch_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_term_course_offering", x => x.term_course_offering_id);
                table.CheckConstraint("CK_term_course_offering_course_code_not_blank", "btrim(course_code) <> ''");
                table.CheckConstraint("CK_term_course_offering_credits_positive", "credits > 0");
                table.ForeignKey(
                    name: "FK_term_course_offering_course_identity_course_identity_id",
                    column: x => x.course_identity_id,
                    principalTable: "course_identity",
                    principalColumn: "course_identity_id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_term_course_offering_l2_import_batch_import_batch_id",
                    column: x => x.import_batch_id,
                    principalTable: "l2_import_batch",
                    principalColumn: "l2_import_batch_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "course_scope",
            columns: table => new
            {
                course_scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_course_offering_id = table.Column<Guid>(type: "uuid", nullable: false),
                scope_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                scope_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_course_scope", x => x.course_scope_id);
                table.CheckConstraint("CK_course_scope_target_consistency", "(scope_type = 'University' AND scope_id IS NULL) OR (scope_type IN ('Faculty', 'Major') AND scope_id IS NOT NULL)");
                table.CheckConstraint("CK_course_scope_type_valid", "scope_type IN ('University', 'Faculty', 'Major')");
                table.ForeignKey(
                    name: "FK_course_scope_term_course_offering_term_course_offering_id",
                    column: x => x.term_course_offering_id,
                    principalTable: "term_course_offering",
                    principalColumn: "term_course_offering_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "section",
            columns: table => new
            {
                section_id = table.Column<Guid>(type: "uuid", nullable: false),
                term_course_offering_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                instructor_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                room_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                capacity = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_section", x => x.section_id);
                table.CheckConstraint("CK_section_capacity_positive", "capacity > 0");
                table.CheckConstraint("CK_section_code_not_blank", "btrim(code) <> ''");
                table.ForeignKey(
                    name: "FK_section_term_course_offering_term_course_offering_id",
                    column: x => x.term_course_offering_id,
                    principalTable: "term_course_offering",
                    principalColumn: "term_course_offering_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "section_schedule",
            columns: table => new
            {
                section_schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                section_id = table.Column<Guid>(type: "uuid", nullable: false),
                day_of_week = table.Column<int>(type: "integer", nullable: false),
                start_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                end_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                room_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_section_schedule", x => x.section_schedule_id);
                table.CheckConstraint("CK_section_schedule_day_valid", "day_of_week >= 0 AND day_of_week <= 6");
                table.CheckConstraint("CK_section_schedule_time_range", "start_time < end_time");
                table.ForeignKey(
                    name: "FK_section_schedule_section_section_id",
                    column: x => x.section_id,
                    principalTable: "section",
                    principalColumn: "section_id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "UQ_cohort_code",
            table: "cohort",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_course_identity_managing_faculty_id",
            table: "course_identity",
            column: "managing_faculty_id");

        migrationBuilder.CreateIndex(
            name: "UQ_course_identity_code",
            table: "course_identity",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_course_prerequisite_prerequisite_course_id",
            table: "course_prerequisite",
            column: "prerequisite_course_id");

        migrationBuilder.CreateIndex(
            name: "UQ_course_prerequisite_pair",
            table: "course_prerequisite",
            columns: CoursePrerequisitePairColumns,
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_course_scope_scope_type_scope_id_offering_id",
            table: "course_scope",
            columns: CourseScopeLookupColumns);

        migrationBuilder.CreateIndex(
            name: "UQ_course_scope_offering_type_scope",
            table: "course_scope",
            columns: CourseScopeUniqueColumns,
            unique: true)
            .Annotation("Npgsql:NullsDistinct", false);

        migrationBuilder.CreateIndex(
            name: "UQ_faculty_code",
            table: "faculty",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_fee_rate_import_batch_id",
            table: "fee_rate",
            column: "import_batch_id");

        migrationBuilder.CreateIndex(
            name: "UQ_fee_rate_school_year_id_source_version",
            table: "fee_rate",
            columns: FeeRateUniqueColumns,
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_l2_import_batch_term_id_status",
            table: "l2_import_batch",
            columns: ImportBatchTermStatusColumns);

        migrationBuilder.CreateIndex(
            name: "UQ_l2_import_batch_term_id_source_version",
            table: "l2_import_batch",
            columns: ImportBatchTermVersionColumns,
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_major_faculty_id",
            table: "major",
            column: "faculty_id");

        migrationBuilder.CreateIndex(
            name: "UQ_major_code",
            table: "major",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_passed_course_course_identity_id",
            table: "passed_course",
            column: "course_identity_id");

        migrationBuilder.CreateIndex(
            name: "IX_passed_course_term_id",
            table: "passed_course",
            column: "term_id");

        migrationBuilder.CreateIndex(
            name: "UQ_passed_course_student_course_term",
            table: "passed_course",
            columns: PassedCourseUniqueColumns,
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UQ_section_term_course_offering_id_code",
            table: "section",
            columns: SectionOfferingCodeColumns,
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_section_schedule_section_id_day_start_end",
            table: "section_schedule",
            columns: SectionScheduleLookupColumns);

        migrationBuilder.CreateIndex(
            name: "IX_term_course_offering_course_identity_id",
            table: "term_course_offering",
            column: "course_identity_id");

        migrationBuilder.CreateIndex(
            name: "IX_term_course_offering_import_batch_id",
            table: "term_course_offering",
            column: "import_batch_id");

        migrationBuilder.CreateIndex(
            name: "IX_term_course_offering_term_id_course_code",
            table: "term_course_offering",
            columns: OfferingTermCourseCodeColumns);

        migrationBuilder.CreateIndex(
            name: "UQ_term_course_offering_term_id_course_identity_id",
            table: "term_course_offering",
            columns: OfferingTermCourseIdColumns,
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "cohort");

        migrationBuilder.DropTable(
            name: "course_prerequisite");

        migrationBuilder.DropTable(
            name: "course_scope");

        migrationBuilder.DropTable(
            name: "fee_rate");

        migrationBuilder.DropTable(
            name: "major");

        migrationBuilder.DropTable(
            name: "passed_course");

        migrationBuilder.DropTable(
            name: "section_schedule");

        migrationBuilder.DropTable(
            name: "section");

        migrationBuilder.DropTable(
            name: "term_course_offering");

        migrationBuilder.DropTable(
            name: "course_identity");

        migrationBuilder.DropTable(
            name: "l2_import_batch");

        migrationBuilder.DropTable(
            name: "faculty");
    }
}
