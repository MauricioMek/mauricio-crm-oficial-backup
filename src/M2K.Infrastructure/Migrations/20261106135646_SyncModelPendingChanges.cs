using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncModelPendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "EnabledModules",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 99,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 35);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "EnabledModules",
                table: "tenants",
                type: "integer",
                nullable: false,
                defaultValue: 35,
                oldClrType: typeof(int),
                oldType: "integer",
                oldDefaultValue: 99);
        }
    }
}
