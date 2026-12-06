using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvidenceService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clues",
                columns: table => new
                {
                    ClueId = table.Column<Guid>(type: "uuid", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequiredEvidenceId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clues", x => x.ClueId);
                });

            migrationBuilder.CreateTable(
                name: "DiscoveredEvidences",
                columns: table => new
                {
                    DiscoveryId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvestigationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EvidenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    DiscoveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveredEvidences", x => x.DiscoveryId);
                });

            migrationBuilder.CreateTable(
                name: "DiscoveryRequirements",
                columns: table => new
                {
                    RequirementId = table.Column<Guid>(type: "uuid", nullable: false),
                    EvidenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequiredEvidenceId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveryRequirements", x => x.RequirementId);
                });

            migrationBuilder.CreateTable(
                name: "Evidences",
                columns: table => new
                {
                    EvidenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    CaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    LocationFound = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsImportant = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evidences", x => x.EvidenceId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clues_CaseId_Name",
                table: "Clues",
                columns: new[] { "CaseId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveredEvidences_InvestigationId_EvidenceId",
                table: "DiscoveredEvidences",
                columns: new[] { "InvestigationId", "EvidenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscoveryRequirements_EvidenceId_RequiredEvidenceId",
                table: "DiscoveryRequirements",
                columns: new[] { "EvidenceId", "RequiredEvidenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Evidences_CaseId_Name",
                table: "Evidences",
                columns: new[] { "CaseId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Clues");

            migrationBuilder.DropTable(
                name: "DiscoveredEvidences");

            migrationBuilder.DropTable(
                name: "DiscoveryRequirements");

            migrationBuilder.DropTable(
                name: "Evidences");
        }
    }
}
