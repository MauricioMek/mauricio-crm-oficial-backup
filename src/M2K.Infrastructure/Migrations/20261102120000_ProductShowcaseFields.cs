using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261102120000_ProductShowcaseFields")]
    public partial class ProductShowcaseFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccentLabel",
                table: "crm_products",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "crm_products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "EstimatedDurationMinutes",
                table: "crm_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "crm_products",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_products_TenantId_DisplayOrder",
                table: "crm_products",
                columns: new[] { "TenantId", "DisplayOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_crm_products_TenantId_DisplayOrder",
                table: "crm_products");

            migrationBuilder.DropColumn(name: "AccentLabel", table: "crm_products");
            migrationBuilder.DropColumn(name: "DisplayOrder", table: "crm_products");
            migrationBuilder.DropColumn(name: "EstimatedDurationMinutes", table: "crm_products");
            migrationBuilder.DropColumn(name: "ImageUrl", table: "crm_products");
        }
    }
}
