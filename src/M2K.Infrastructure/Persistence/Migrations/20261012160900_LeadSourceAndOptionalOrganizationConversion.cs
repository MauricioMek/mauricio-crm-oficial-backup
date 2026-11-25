using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LeadSourceAndOptionalOrganizationConversion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "leads",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Source",
                table: "leads");
        }
    }
}
