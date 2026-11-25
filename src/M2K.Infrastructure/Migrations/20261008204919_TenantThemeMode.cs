using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TenantThemeMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ThemeMode",
                table: "tenants",
                type: "character varying(5)",
                maxLength: 5,
                nullable: false,
                defaultValue: "dark");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ThemeMode",
                table: "tenants");
        }
    }
}
