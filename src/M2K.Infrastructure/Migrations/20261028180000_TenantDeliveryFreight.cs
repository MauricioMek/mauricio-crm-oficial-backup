using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261028180000_TenantDeliveryFreight")]
    public partial class TenantDeliveryFreight : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(name: "DeliveryBaseFee", table: "tenants", type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<decimal>(name: "DeliveryFranchiseKm", table: "tenants", type: "numeric(8,2)", precision: 8, scale: 2, nullable: false, defaultValue: 0m);
            migrationBuilder.AddColumn<string>(name: "DeliveryOriginZipCode", table: "tenants", type: "character varying(8)", maxLength: 8, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "DeliveryPricePerKm", table: "tenants", type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "delivery_distance_cache",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginZipCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    DestinationZipCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    DistanceKm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_delivery_distance_cache", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_delivery_distance_cache_TenantId_OriginZipCode_DestinationZipCode",
                table: "delivery_distance_cache",
                columns: new[] { "TenantId", "OriginZipCode", "DestinationZipCode" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "delivery_distance_cache");
            migrationBuilder.DropColumn(name: "DeliveryBaseFee", table: "tenants");
            migrationBuilder.DropColumn(name: "DeliveryFranchiseKm", table: "tenants");
            migrationBuilder.DropColumn(name: "DeliveryOriginZipCode", table: "tenants");
            migrationBuilder.DropColumn(name: "DeliveryPricePerKm", table: "tenants");
        }
    }
}
