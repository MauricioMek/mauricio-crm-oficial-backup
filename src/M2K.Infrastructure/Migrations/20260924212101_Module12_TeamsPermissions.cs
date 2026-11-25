using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace M2K.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Module12_TeamsPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "crm_teams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    LeaderId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_teams", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "crm_team_members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crm_team_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_crm_team_members_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_crm_team_members_crm_teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "crm_teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_crm_team_members_AccountId",
                table: "crm_team_members",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_team_members_TeamId",
                table: "crm_team_members",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_crm_team_members_TenantId_TeamId_AccountId",
                table: "crm_team_members",
                columns: new[] { "TenantId", "TeamId", "AccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_crm_teams_TenantId_Name",
                table: "crm_teams",
                columns: new[] { "TenantId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "crm_team_members");

            migrationBuilder.DropTable(
                name: "crm_teams");
        }
    }
}
