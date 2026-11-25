using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261105140000_AddAttendanceAlertSettings")]
    public partial class AddAttendanceAlertSettings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "AiWelcomeMessage", table: "tenants", type: "character varying(300)", maxLength: 300, nullable: true);
            migrationBuilder.AddColumn<string>(name: "OwnerAlertPhone", table: "tenants", type: "character varying(30)", maxLength: 30, nullable: true);
            migrationBuilder.AddColumn<bool>(name: "EnableHumanHandoffAlerts", table: "tenants", type: "boolean", nullable: false, defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(name: "ConsentAt", table: "customer_personal_links", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ConsentSource", table: "customer_personal_links", type: "character varying(40)", maxLength: 40, nullable: true);

            migrationBuilder.CreateTable(
                name: "attendance_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhoneKey = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Phone = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    IsAiMuted = table.Column<bool>(type: "boolean", nullable: false),
                    MutedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NeedsHumanAttention = table.Column<bool>(type: "boolean", nullable: false),
                    HumanAttentionReasonCode = table.Column<int>(type: "integer", nullable: true),
                    HumanAttentionRequestedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_attendance_sessions", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_attendance_sessions_TenantId_PhoneKey",
                table: "attendance_sessions",
                columns: new[] { "TenantId", "PhoneKey" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "attendance_sessions");
            migrationBuilder.DropColumn(name: "ConsentAt", table: "customer_personal_links");
            migrationBuilder.DropColumn(name: "ConsentSource", table: "customer_personal_links");
            migrationBuilder.DropColumn(name: "AiWelcomeMessage", table: "tenants");
            migrationBuilder.DropColumn(name: "OwnerAlertPhone", table: "tenants");
            migrationBuilder.DropColumn(name: "EnableHumanHandoffAlerts", table: "tenants");
        }
    }
}
