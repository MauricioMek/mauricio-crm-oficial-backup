using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProductCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoryId",
                table: "crm_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "crm_product_categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_product_categories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_products_CategoryId",
                table: "crm_products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_product_categories_TenantId",
                table: "crm_product_categories",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_product_categories_TenantId_DisplayOrder",
                table: "crm_product_categories",
                columns: new[] { "TenantId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_crm_product_categories_TenantId_Name",
                table: "crm_product_categories",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO crm_product_categories ("Id", "Name", "DisplayOrder", "IsActive", "CreatedAtUtc", "TenantId")
                SELECT gen_random_uuid(), src."Category", src.ord - 1, TRUE, NOW(), src."TenantId"
                FROM (
                    SELECT "TenantId", "Category", ROW_NUMBER() OVER (PARTITION BY "TenantId" ORDER BY "Category") AS ord
                    FROM crm_products
                    GROUP BY "TenantId", "Category"
                ) src;

                UPDATE crm_products p
                SET "CategoryId" = c."Id"
                FROM crm_product_categories c
                WHERE c."TenantId" = p."TenantId" AND c."Name" = p."Category";
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_crm_products_crm_product_categories_CategoryId",
                table: "crm_products",
                column: "CategoryId",
                principalTable: "crm_product_categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_crm_products_crm_product_categories_CategoryId",
                table: "crm_products");

            migrationBuilder.DropTable(
                name: "crm_product_categories");

            migrationBuilder.DropIndex(
                name: "IX_crm_products_CategoryId",
                table: "crm_products");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "crm_products");
        }
    }
}
