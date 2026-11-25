using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261109120000_MeteringAndThreePlans")]
    public partial class MeteringAndThreePlans : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "WhatsappChannel", table: "tenants", type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "evolution");
            migrationBuilder.AddColumn<string>(name: "MetaPhoneNumberId", table: "tenants", type: "character varying(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<int>(name: "MessageTier1Limit", table: "tenants", type: "integer", nullable: false, defaultValue: 1800);
            migrationBuilder.AddColumn<decimal>(name: "MessageTier1Rate", table: "tenants", type: "numeric(10,4)", precision: 10, scale: 4, nullable: false, defaultValue: 0.20m);
            migrationBuilder.AddColumn<decimal>(name: "MessageTier2Rate", table: "tenants", type: "numeric(10,4)", precision: 10, scale: 4, nullable: false, defaultValue: 0.35m);
            migrationBuilder.CreateIndex(name: "IX_tenants_MetaPhoneNumberId", table: "tenants", column: "MetaPhoneNumberId");

            migrationBuilder.CreateTable(
                name: "tenant_message_usage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Period = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    MessageCount = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_tenant_message_usage", x => x.Id));
            migrationBuilder.CreateIndex(name: "IX_tenant_message_usage_TenantId_Period", table: "tenant_message_usage", columns: new[] { "TenantId", "Period" }, unique: true);

            // Three plans: Start (Basic) loses Pipeline and Alerts, Pro gains the four new feature bits, Enterprise becomes All.
            // New bits: Alerts 4096 + Pipeline 8192 + BrandColors 16384 + AiTone 32768 = 61440; All = 65535.
            migrationBuilder.Sql("UPDATE tenants SET \"EnabledModules\" = \"EnabledModules\" | 61440 WHERE \"Plan\" = 'Professional';");
            migrationBuilder.Sql("UPDATE tenants SET \"EnabledModules\" = 65535 WHERE \"Plan\" = 'Master';");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "tenant_message_usage");
            migrationBuilder.DropIndex(name: "IX_tenants_MetaPhoneNumberId", table: "tenants");
            migrationBuilder.DropColumn(name: "WhatsappChannel", table: "tenants");
            migrationBuilder.DropColumn(name: "MetaPhoneNumberId", table: "tenants");
            migrationBuilder.DropColumn(name: "MessageTier1Limit", table: "tenants");
            migrationBuilder.DropColumn(name: "MessageTier1Rate", table: "tenants");
            migrationBuilder.DropColumn(name: "MessageTier2Rate", table: "tenants");
            migrationBuilder.Sql("UPDATE tenants SET \"EnabledModules\" = \"EnabledModules\" & 4095 WHERE \"Plan\" IN ('Professional', 'Master');");
        }
    }
}
