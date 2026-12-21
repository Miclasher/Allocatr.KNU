using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class _20261221162032_Initial_Domain_Model : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "allocation");

        migrationBuilder.EnsureSchema(
            name: "auditing");

        migrationBuilder.EnsureSchema(
            name: "campaigns");

        migrationBuilder.EnsureSchema(
            name: "documents");

        migrationBuilder.EnsureSchema(
            name: "structure");

        migrationBuilder.EnsureSchema(
            name: "notifications");

        migrationBuilder.EnsureSchema(
            name: "users");

        migrationBuilder.EnsureSchema(
            name: "research");

        migrationBuilder.EnsureSchema(
            name: "topics");

        migrationBuilder.CreateTable(
            name: "organizational_units",
            schema: "structure",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name_ua = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                name_en = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                short_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                faculty_id = table.Column<Guid>(type: "uuid", nullable: true),
                head_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                dean_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organizational_units", x => x.id);
                table.ForeignKey(
                    name: "fk_organizational_units_organizational_units_faculty_id",
                    column: x => x.faculty_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "research_interests",
            schema: "research",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                label = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                embedding = table.Column<float[]>(type: "real[]", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_research_interests", x => x.id);
                table.ForeignKey(
                    name: "fk_research_interests_research_interests_parent_id",
                    column: x => x.parent_id,
                    principalSchema: "research",
                    principalTable: "research_interests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "user_accounts",
            schema: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                corp_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                first_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                last_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                middle_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                email_verified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                onboarding_completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_login_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_accounts", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "document_templates",
            schema: "documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                body = table.Column<string>(type: "text", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_document_templates", x => x.id);
                table.ForeignKey(
                    name: "fk_document_templates_organizational_units_unit_id",
                    column: x => x.unit_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "educational_programs",
            schema: "structure",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                faculty_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                specialty_code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                degree_level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                duration_years = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_educational_programs", x => x.id);
                table.ForeignKey(
                    name: "fk_educational_programs_faculties_faculty_id",
                    column: x => x.faculty_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "notifications",
            schema: "notifications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                recipient_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                body = table.Column<string>(type: "text", nullable: true),
                link = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                payload = table.Column<string>(type: "jsonb", nullable: true),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                read_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_notifications", x => x.id);
                table.ForeignKey(
                    name: "fk_notifications_user_accounts_recipient_id",
                    column: x => x.recipient_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "educational_program_departments",
            schema: "structure",
            columns: table => new
            {
                educational_program_id = table.Column<Guid>(type: "uuid", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_educational_program_departments", x => new { x.educational_program_id, x.department_id });
                table.ForeignKey(
                    name: "fk_educational_program_departments_departments_department_id",
                    column: x => x.department_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_educational_program_departments_educational_programs_educat",
                    column: x => x.educational_program_id,
                    principalSchema: "structure",
                    principalTable: "educational_programs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "student_groups",
            schema: "structure",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                program_id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                admission_year = table.Column<int>(type: "integer", nullable: false),
                study_year = table.Column<int>(type: "integer", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: true),
                department_assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_student_groups", x => x.id);
                table.ForeignKey(
                    name: "fk_student_groups_departments_department_id",
                    column: x => x.department_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_student_groups_educational_programs_program_id",
                    column: x => x.program_id,
                    principalSchema: "structure",
                    principalTable: "educational_programs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "profiles",
            schema: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                granted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                bio = table.Column<string>(type: "text", nullable: true),
                research_statement = table.Column<string>(type: "text", nullable: true),
                contact_links = table.Column<string[]>(type: "text[]", nullable: true),
                embedding = table.Column<float[]>(type: "real[]", nullable: true),
                embedding_updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                group_id = table.Column<Guid>(type: "uuid", nullable: true),
                student_card_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                gpa = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                gpa_updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                gpa_updated_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                position = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                academic_degree = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                academic_title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                verification_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                verified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                default_slot_capacity = table.Column<int>(type: "integer", nullable: true),
                permissions = table.Column<string[]>(type: "text[]", nullable: true),
                scope_unit_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_profiles", x => x.id);
                table.CheckConstraint("ck_profiles_gpa", "gpa BETWEEN 0 AND 100");
                table.ForeignKey(
                    name: "fk_profiles_organizational_units_scope_unit_id",
                    column: x => x.scope_unit_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_profiles_profiles_gpa_updated_by_id",
                    column: x => x.gpa_updated_by_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_profiles_student_groups_group_id",
                    column: x => x.group_id,
                    principalSchema: "structure",
                    principalTable: "student_groups",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_profiles_user_accounts_user_id",
                    column: x => x.user_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "campaigns",
            schema: "campaigns",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                work_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                academic_year = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                target_study_year = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                max_preferences = table.Column<int>(type: "integer", nullable: false),
                invite_limit_per_supervisor = table.Column<int>(type: "integer", nullable: false),
                organizer_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_campaigns", x => x.id);
                table.ForeignKey(
                    name: "fk_campaigns_admin_profiles_organizer_id",
                    column: x => x.organizer_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "profile_interests",
            schema: "users",
            columns: table => new
            {
                academic_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                research_interest_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_profile_interests", x => new { x.academic_profile_id, x.research_interest_id });
                table.ForeignKey(
                    name: "fk_profile_interests_profiles_academic_profile_id",
                    column: x => x.academic_profile_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_profile_interests_research_interests_research_interest_id",
                    column: x => x.research_interest_id,
                    principalSchema: "research",
                    principalTable: "research_interests",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "supervisor_departments",
            schema: "users",
            columns: table => new
            {
                supervisor_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_supervisor_departments", x => new { x.supervisor_profile_id, x.department_id });
                table.ForeignKey(
                    name: "fk_supervisor_departments_departments_department_id",
                    column: x => x.department_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_supervisor_departments_supervisor_profiles_supervisor_profi",
                    column: x => x.supervisor_profile_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "supervisor_role_requests",
            schema: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                department_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                position = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                justification = table.Column<string>(type: "text", nullable: false),
                submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                reviewed_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                review_comment = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_supervisor_role_requests", x => x.id);
                table.ForeignKey(
                    name: "fk_supervisor_role_requests_admin_profiles_reviewed_by_id",
                    column: x => x.reviewed_by_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_supervisor_role_requests_departments_department_id",
                    column: x => x.department_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_supervisor_role_requests_user_accounts_user_id",
                    column: x => x.user_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "audit_log_entries",
            schema: "auditing",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                impersonated_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: true),
                unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                entity_type = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                severity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                message = table.Column<string>(type: "text", nullable: false),
                failure_reason = table.Column<string>(type: "text", nullable: true),
                ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                user_agent = table.Column<string>(type: "text", nullable: true),
                request_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_log_entries", x => x.id);
                table.ForeignKey(
                    name: "fk_audit_log_entries_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_audit_log_entries_organizational_units_unit_id",
                    column: x => x.unit_id,
                    principalSchema: "structure",
                    principalTable: "organizational_units",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_audit_log_entries_user_accounts_actor_id",
                    column: x => x.actor_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_audit_log_entries_user_accounts_impersonated_user_id",
                    column: x => x.impersonated_user_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "campaign_programs",
            schema: "campaigns",
            columns: table => new
            {
                allocation_campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                educational_program_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_campaign_programs", x => new { x.allocation_campaign_id, x.educational_program_id });
                table.ForeignKey(
                    name: "fk_campaign_programs_campaigns_allocation_campaign_id",
                    column: x => x.allocation_campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_campaign_programs_educational_programs_educational_program_",
                    column: x => x.educational_program_id,
                    principalSchema: "structure",
                    principalTable: "educational_programs",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "campaign_stages",
            schema: "campaigns",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                order_index = table.Column<int>(type: "integer", nullable: false),
                starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_campaign_stages", x => x.id);
                table.ForeignKey(
                    name: "fk_campaign_stages_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "invitations",
            schema: "allocation",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                supervisor_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                message = table.Column<string>(type: "text", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                responded_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                decline_reason = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_invitations", x => x.id);
                table.ForeignKey(
                    name: "fk_invitations_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_invitations_student_profiles_student_id",
                    column: x => x.student_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_invitations_supervisor_profiles_supervisor_id",
                    column: x => x.supervisor_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "preference_lists",
            schema: "allocation",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                submitted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_preference_lists", x => x.id);
                table.ForeignKey(
                    name: "fk_preference_lists_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_preference_lists_student_profiles_student_id",
                    column: x => x.student_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "supervisor_quotas",
            schema: "campaigns",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                supervisor_id = table.Column<Guid>(type: "uuid", nullable: false),
                requested_slots = table.Column<int>(type: "integer", nullable: false),
                approved_slots = table.Column<int>(type: "integer", nullable: false),
                filled_slots = table.Column<int>(type: "integer", nullable: false),
                updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_supervisor_quotas", x => x.id);
                table.CheckConstraint("ck_supervisor_quotas_slots", "filled_slots BETWEEN 0 AND approved_slots");
                table.ForeignKey(
                    name: "fk_supervisor_quotas_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_supervisor_quotas_supervisor_profiles_supervisor_id",
                    column: x => x.supervisor_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "audit_field_changes",
            schema: "auditing",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                field_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                old_value = table.Column<string>(type: "jsonb", nullable: true),
                new_value = table.Column<string>(type: "jsonb", nullable: true),
                audit_log_entry_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_field_changes", x => x.id);
                table.ForeignKey(
                    name: "fk_audit_field_changes_audit_log_entries_audit_log_entry_id",
                    column: x => x.audit_log_entry_id,
                    principalSchema: "auditing",
                    principalTable: "audit_log_entries",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "preference_items",
            schema: "allocation",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                preference_list_id = table.Column<Guid>(type: "uuid", nullable: false),
                supervisor_id = table.Column<Guid>(type: "uuid", nullable: false),
                rank = table.Column<int>(type: "integer", nullable: false),
                motivation = table.Column<string>(type: "text", nullable: true),
                semantic_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: true),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                decision_comment = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_preference_items", x => x.id);
                table.ForeignKey(
                    name: "fk_preference_items_preference_lists_preference_list_id",
                    column: x => x.preference_list_id,
                    principalSchema: "allocation",
                    principalTable: "preference_lists",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_preference_items_supervisor_profiles_supervisor_id",
                    column: x => x.supervisor_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "assignments",
            schema: "allocation",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                campaign_id = table.Column<Guid>(type: "uuid", nullable: false),
                student_id = table.Column<Guid>(type: "uuid", nullable: false),
                supervisor_id = table.Column<Guid>(type: "uuid", nullable: false),
                source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                matched_preference_rank = table.Column<int>(type: "integer", nullable: true),
                invitation_id = table.Column<Guid>(type: "uuid", nullable: true),
                preference_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                corrected_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                correction_reason = table.Column<string>(type: "text", nullable: true),
                replaces_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_assignments", x => x.id);
                table.ForeignKey(
                    name: "fk_assignments_admin_profiles_corrected_by_id",
                    column: x => x.corrected_by_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_assignments_replaces_id",
                    column: x => x.replaces_id,
                    principalSchema: "allocation",
                    principalTable: "assignments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_campaigns_campaign_id",
                    column: x => x.campaign_id,
                    principalSchema: "campaigns",
                    principalTable: "campaigns",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_invitations_invitation_id",
                    column: x => x.invitation_id,
                    principalSchema: "allocation",
                    principalTable: "invitations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_preference_items_preference_item_id",
                    column: x => x.preference_item_id,
                    principalSchema: "allocation",
                    principalTable: "preference_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_student_profiles_student_id",
                    column: x => x.student_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignments_supervisor_profiles_supervisor_id",
                    column: x => x.supervisor_id,
                    principalSchema: "users",
                    principalTable: "profiles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "topic_proposals",
            schema: "topics",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                proposed_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                title_ua = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                title_en = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                annotation = table.Column<string>(type: "text", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                proposed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                review_comment = table.Column<string>(type: "text", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_topic_proposals", x => x.id);
                table.ForeignKey(
                    name: "fk_topic_proposals_assignments_assignment_id",
                    column: x => x.assignment_id,
                    principalSchema: "allocation",
                    principalTable: "assignments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_topic_proposals_user_accounts_proposed_by_id",
                    column: x => x.proposed_by_id,
                    principalSchema: "users",
                    principalTable: "user_accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "generated_documents",
            schema: "documents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                topic_id = table.Column<Guid>(type: "uuid", nullable: false),
                template_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                format = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                file_uri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                checksum = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                generated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                signature_status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_generated_documents", x => x.id);
                table.ForeignKey(
                    name: "fk_generated_documents_assignments_assignment_id",
                    column: x => x.assignment_id,
                    principalSchema: "allocation",
                    principalTable: "assignments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_generated_documents_document_templates_template_id",
                    column: x => x.template_id,
                    principalSchema: "documents",
                    principalTable: "document_templates",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_generated_documents_topic_proposals_topic_id",
                    column: x => x.topic_id,
                    principalSchema: "topics",
                    principalTable: "topic_proposals",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_assignments_campaign_id_student_id",
            schema: "allocation",
            table: "assignments",
            columns: new[] { "campaign_id", "student_id" },
            unique: true,
            filter: "status = 'Active'");

        migrationBuilder.CreateIndex(
            name: "ix_assignments_corrected_by_id",
            schema: "allocation",
            table: "assignments",
            column: "corrected_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignments_invitation_id",
            schema: "allocation",
            table: "assignments",
            column: "invitation_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_assignments_preference_item_id",
            schema: "allocation",
            table: "assignments",
            column: "preference_item_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_assignments_replaces_id",
            schema: "allocation",
            table: "assignments",
            column: "replaces_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_assignments_student_id",
            schema: "allocation",
            table: "assignments",
            column: "student_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignments_supervisor_id",
            schema: "allocation",
            table: "assignments",
            column: "supervisor_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_field_changes_audit_log_entry_id",
            schema: "auditing",
            table: "audit_field_changes",
            column: "audit_log_entry_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_actor_id",
            schema: "auditing",
            table: "audit_log_entries",
            column: "actor_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_campaign_id",
            schema: "auditing",
            table: "audit_log_entries",
            column: "campaign_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_correlation_id",
            schema: "auditing",
            table: "audit_log_entries",
            column: "correlation_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_entity_type_entity_id",
            schema: "auditing",
            table: "audit_log_entries",
            columns: new[] { "entity_type", "entity_id" });

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_impersonated_user_id",
            schema: "auditing",
            table: "audit_log_entries",
            column: "impersonated_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_occurred_at",
            schema: "auditing",
            table: "audit_log_entries",
            column: "occurred_at");

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_entries_unit_id",
            schema: "auditing",
            table: "audit_log_entries",
            column: "unit_id");

        migrationBuilder.CreateIndex(
            name: "ix_campaign_programs_educational_program_id",
            schema: "campaigns",
            table: "campaign_programs",
            column: "educational_program_id");

        migrationBuilder.CreateIndex(
            name: "ix_campaign_stages_campaign_id_type",
            schema: "campaigns",
            table: "campaign_stages",
            columns: new[] { "campaign_id", "type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_campaigns_organizer_id",
            schema: "campaigns",
            table: "campaigns",
            column: "organizer_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_templates_unit_id_type_version",
            schema: "documents",
            table: "document_templates",
            columns: new[] { "unit_id", "type", "version" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_educational_program_departments_department_id",
            schema: "structure",
            table: "educational_program_departments",
            column: "department_id");

        migrationBuilder.CreateIndex(
            name: "ix_educational_programs_code",
            schema: "structure",
            table: "educational_programs",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_educational_programs_faculty_id",
            schema: "structure",
            table: "educational_programs",
            column: "faculty_id");

        migrationBuilder.CreateIndex(
            name: "ix_generated_documents_assignment_id",
            schema: "documents",
            table: "generated_documents",
            column: "assignment_id");

        migrationBuilder.CreateIndex(
            name: "ix_generated_documents_template_id",
            schema: "documents",
            table: "generated_documents",
            column: "template_id");

        migrationBuilder.CreateIndex(
            name: "ix_generated_documents_topic_id",
            schema: "documents",
            table: "generated_documents",
            column: "topic_id");

        migrationBuilder.CreateIndex(
            name: "ix_invitations_campaign_id_student_id",
            schema: "allocation",
            table: "invitations",
            columns: new[] { "campaign_id", "student_id" });

        migrationBuilder.CreateIndex(
            name: "ix_invitations_campaign_id_supervisor_id",
            schema: "allocation",
            table: "invitations",
            columns: new[] { "campaign_id", "supervisor_id" });

        migrationBuilder.CreateIndex(
            name: "ix_invitations_student_id",
            schema: "allocation",
            table: "invitations",
            column: "student_id");

        migrationBuilder.CreateIndex(
            name: "ix_invitations_supervisor_id",
            schema: "allocation",
            table: "invitations",
            column: "supervisor_id");

        migrationBuilder.CreateIndex(
            name: "ix_notifications_recipient_id_created_at",
            schema: "notifications",
            table: "notifications",
            columns: new[] { "recipient_id", "created_at" });

        migrationBuilder.CreateIndex(
            name: "ix_organizational_units_code",
            schema: "structure",
            table: "organizational_units",
            column: "code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_organizational_units_faculty_id",
            schema: "structure",
            table: "organizational_units",
            column: "faculty_id");

        migrationBuilder.CreateIndex(
            name: "ix_preference_items_preference_list_id_supervisor_id",
            schema: "allocation",
            table: "preference_items",
            columns: new[] { "preference_list_id", "supervisor_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_preference_items_supervisor_id",
            schema: "allocation",
            table: "preference_items",
            column: "supervisor_id");

        migrationBuilder.CreateIndex(
            name: "ix_preference_lists_campaign_id_student_id",
            schema: "allocation",
            table: "preference_lists",
            columns: new[] { "campaign_id", "student_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_preference_lists_student_id",
            schema: "allocation",
            table: "preference_lists",
            column: "student_id");

        migrationBuilder.CreateIndex(
            name: "ix_profile_interests_research_interest_id",
            schema: "users",
            table: "profile_interests",
            column: "research_interest_id");

        migrationBuilder.CreateIndex(
            name: "ix_profiles_gpa_updated_by_id",
            schema: "users",
            table: "profiles",
            column: "gpa_updated_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_profiles_group_id",
            schema: "users",
            table: "profiles",
            column: "group_id");

        migrationBuilder.CreateIndex(
            name: "ix_profiles_scope_unit_id",
            schema: "users",
            table: "profiles",
            column: "scope_unit_id");

        migrationBuilder.CreateIndex(
            name: "ix_profiles_student_card_number",
            schema: "users",
            table: "profiles",
            column: "student_card_number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_profiles_user_id_role",
            schema: "users",
            table: "profiles",
            columns: new[] { "user_id", "role" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_research_interests_label",
            schema: "research",
            table: "research_interests",
            column: "label",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_research_interests_parent_id",
            schema: "research",
            table: "research_interests",
            column: "parent_id");

        migrationBuilder.CreateIndex(
            name: "ix_student_groups_code_admission_year",
            schema: "structure",
            table: "student_groups",
            columns: new[] { "code", "admission_year" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_student_groups_department_id",
            schema: "structure",
            table: "student_groups",
            column: "department_id");

        migrationBuilder.CreateIndex(
            name: "ix_student_groups_program_id",
            schema: "structure",
            table: "student_groups",
            column: "program_id");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_departments_department_id",
            schema: "users",
            table: "supervisor_departments",
            column: "department_id");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_quotas_campaign_id_supervisor_id",
            schema: "campaigns",
            table: "supervisor_quotas",
            columns: new[] { "campaign_id", "supervisor_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_quotas_supervisor_id",
            schema: "campaigns",
            table: "supervisor_quotas",
            column: "supervisor_id");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_role_requests_department_id",
            schema: "users",
            table: "supervisor_role_requests",
            column: "department_id");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_role_requests_reviewed_by_id",
            schema: "users",
            table: "supervisor_role_requests",
            column: "reviewed_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_role_requests_status",
            schema: "users",
            table: "supervisor_role_requests",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_supervisor_role_requests_user_id",
            schema: "users",
            table: "supervisor_role_requests",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_topic_proposals_assignment_id_version",
            schema: "topics",
            table: "topic_proposals",
            columns: new[] { "assignment_id", "version" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_topic_proposals_proposed_by_id",
            schema: "topics",
            table: "topic_proposals",
            column: "proposed_by_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_accounts_corp_email",
            schema: "users",
            table: "user_accounts",
            column: "corp_email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_field_changes",
            schema: "auditing");

        migrationBuilder.DropTable(
            name: "campaign_programs",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "campaign_stages",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "educational_program_departments",
            schema: "structure");

        migrationBuilder.DropTable(
            name: "generated_documents",
            schema: "documents");

        migrationBuilder.DropTable(
            name: "notifications",
            schema: "notifications");

        migrationBuilder.DropTable(
            name: "profile_interests",
            schema: "users");

        migrationBuilder.DropTable(
            name: "supervisor_departments",
            schema: "users");

        migrationBuilder.DropTable(
            name: "supervisor_quotas",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "supervisor_role_requests",
            schema: "users");

        migrationBuilder.DropTable(
            name: "audit_log_entries",
            schema: "auditing");

        migrationBuilder.DropTable(
            name: "document_templates",
            schema: "documents");

        migrationBuilder.DropTable(
            name: "topic_proposals",
            schema: "topics");

        migrationBuilder.DropTable(
            name: "research_interests",
            schema: "research");

        migrationBuilder.DropTable(
            name: "assignments",
            schema: "allocation");

        migrationBuilder.DropTable(
            name: "invitations",
            schema: "allocation");

        migrationBuilder.DropTable(
            name: "preference_items",
            schema: "allocation");

        migrationBuilder.DropTable(
            name: "preference_lists",
            schema: "allocation");

        migrationBuilder.DropTable(
            name: "campaigns",
            schema: "campaigns");

        migrationBuilder.DropTable(
            name: "profiles",
            schema: "users");

        migrationBuilder.DropTable(
            name: "student_groups",
            schema: "structure");

        migrationBuilder.DropTable(
            name: "user_accounts",
            schema: "users");

        migrationBuilder.DropTable(
            name: "educational_programs",
            schema: "structure");

        migrationBuilder.DropTable(
            name: "organizational_units",
            schema: "structure");
    }
}
