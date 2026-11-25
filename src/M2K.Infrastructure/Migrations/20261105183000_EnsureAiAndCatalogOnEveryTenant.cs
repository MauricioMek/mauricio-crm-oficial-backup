using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261105183000_EnsureAiAndCatalogOnEveryTenant")]
    public partial class EnsureAiAndCatalogOnEveryTenant : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Ai = 32, Catalog = 64. Every tenant keeps 24h AI and the public catalog.
            migrationBuilder.Sql("""UPDATE tenants SET "EnabledModules" = "EnabledModules" | 96 WHERE ("EnabledModules" & 96) <> 96;""");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
