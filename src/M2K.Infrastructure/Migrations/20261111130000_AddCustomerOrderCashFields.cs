using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261111130000_AddCustomerOrderCashFields")]
    public partial class AddCustomerOrderCashFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "PaymentStatus", table: "crm_orders", type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Pending");
            migrationBuilder.AddColumn<string>(name: "PaymentMethod", table: "crm_orders", type: "character varying(40)", maxLength: 40, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "PaidAmount", table: "crm_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "PaidAtUtc", table: "crm_orders", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "DeliveryFreightAmount", table: "crm_orders", type: "numeric(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "PaymentStatus", table: "crm_orders");
            migrationBuilder.DropColumn(name: "PaymentMethod", table: "crm_orders");
            migrationBuilder.DropColumn(name: "PaidAmount", table: "crm_orders");
            migrationBuilder.DropColumn(name: "PaidAtUtc", table: "crm_orders");
            migrationBuilder.DropColumn(name: "DeliveryFreightAmount", table: "crm_orders");
        }
    }
}
