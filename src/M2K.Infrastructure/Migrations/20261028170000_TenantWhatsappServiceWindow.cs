using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261028170000_TenantWhatsappServiceWindow")]
    public partial class TenantWhatsappServiceWindow : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "DeliveryEstimateMinutes", table: "tenants", type: "integer", nullable: true);
            migrationBuilder.AddColumn<int>(name: "PickupEstimateMinutes", table: "tenants", type: "integer", nullable: true);
            migrationBuilder.AddColumn<string>(name: "WhatsappServiceDays", table: "tenants", type: "character varying(20)", maxLength: 20, nullable: true);
            migrationBuilder.AddColumn<string>(name: "WhatsappServiceEnd", table: "tenants", type: "character varying(5)", maxLength: 5, nullable: true);
            migrationBuilder.AddColumn<string>(name: "WhatsappServiceStart", table: "tenants", type: "character varying(5)", maxLength: 5, nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "DeliveryEstimateMinutes", table: "tenants");
            migrationBuilder.DropColumn(name: "PickupEstimateMinutes", table: "tenants");
            migrationBuilder.DropColumn(name: "WhatsappServiceDays", table: "tenants");
            migrationBuilder.DropColumn(name: "WhatsappServiceEnd", table: "tenants");
            migrationBuilder.DropColumn(name: "WhatsappServiceStart", table: "tenants");
        }
    }
}
