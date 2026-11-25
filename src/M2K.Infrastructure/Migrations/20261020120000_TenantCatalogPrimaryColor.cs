using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261020120000_TenantCatalogPrimaryColor")]
    public partial class TenantCatalogPrimaryColor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CatalogPrimaryColorHex",
                table: "tenants",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CatalogThemeMode",
                table: "tenants",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CatalogPrimaryColorHex",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "CatalogThemeMode",
                table: "tenants");
        }
    }
}
