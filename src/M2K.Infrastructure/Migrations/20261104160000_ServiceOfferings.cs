using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261104160000_ServiceOfferings")]
    public partial class ServiceOfferings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreparationNotes",
                table: "crm_products",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ServiceModalities",
                table: "crm_products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE crm_products
                SET "ServiceModalities" = 1
                WHERE "Type" = 1 AND "ServiceModalities" = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "PreparationNotes", table: "crm_products");
            migrationBuilder.DropColumn(name: "ServiceModalities", table: "crm_products");
        }
    }
}
