using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261106150000_AddWhatsappAiTestMode")]
    public partial class AddWhatsappAiTestMode : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "WhatsappAiTestMode", table: "tenants", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>(name: "WhatsappAiTestNumbers", table: "tenants", type: "character varying(1000)", maxLength: 1000, nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "WhatsappAiTestMode", table: "tenants");
            migrationBuilder.DropColumn(name: "WhatsappAiTestNumbers", table: "tenants");
        }
    }
}
