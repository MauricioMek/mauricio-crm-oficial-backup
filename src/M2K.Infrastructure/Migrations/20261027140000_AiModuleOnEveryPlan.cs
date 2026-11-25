using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261027140000_AiModuleOnEveryPlan")]
    public partial class AiModuleOnEveryPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""UPDATE tenants SET "EnabledModules" = "EnabledModules" | 32 WHERE ("EnabledModules" & 32) = 0;""");
            migrationBuilder.AlterColumn<int>(
                name: "EnabledModules",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 35,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 3);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "EnabledModules",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 3,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 35);
        }
    }
}
