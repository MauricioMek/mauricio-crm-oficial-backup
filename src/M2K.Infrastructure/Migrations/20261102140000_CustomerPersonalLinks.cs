using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using M2K.Infrastructure.Persistence;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261102140000_CustomerPersonalLinks")]
    public partial class CustomerPersonalLinks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_personal_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PhoneKey = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Phone = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                    Code = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    LastZipCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    LastStreet = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    LastNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    LastDistrict = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    LastCity = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    LastComplement = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_customer_personal_links", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_customer_personal_links_Code",
                table: "customer_personal_links",
                column: "Code",
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_customer_personal_links_TenantId_PhoneKey",
                table: "customer_personal_links",
                columns: new[] { "TenantId", "PhoneKey" },
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_customer_personal_links_TenantId",
                table: "customer_personal_links",
                column: "TenantId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "customer_personal_links");
        }
    }
}
