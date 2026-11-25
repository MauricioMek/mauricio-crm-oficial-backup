using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Module5_FormsCapture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "crm_form_submissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FormId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PayloadJson = table.Column<string>(type: "text", nullable: false),
                    CreatedLeadId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_form_submissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "crm_forms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PublicToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TargetPipelineId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetStageId = table.Column<Guid>(type: "uuid", nullable: true),
                    FieldsJson = table.Column<string>(type: "text", nullable: false),
                    SubmissionsCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_forms", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_form_submissions_TenantId",
                table: "crm_form_submissions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_form_submissions_TenantId_FormId",
                table: "crm_form_submissions",
                columns: new[] { "TenantId", "FormId" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_form_submissions_TenantId_SubmittedAtUtc",
                table: "crm_form_submissions",
                columns: new[] { "TenantId", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_forms_PublicToken",
                table: "crm_forms",
                column: "PublicToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_forms_TenantId",
                table: "crm_forms",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_forms_TenantId_Slug",
                table: "crm_forms",
                columns: new[] { "TenantId", "Slug" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_form_submissions");

            migrationBuilder.DropTable(
                name: "crm_forms");
        }
    }
}
