using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvidenceService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clues",
                columns: table => new
                {
                    ClueId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequiredEvidenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clues", x => x.ClueId);
                });

            migrationBuilder.CreateTable(
                name: "DiscoveredEvidences",
                columns: table => new
                {
                    DiscoveryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvestigationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvidenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DiscoveredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveredEvidences", x => x.DiscoveryId);
                });

            migrationBuilder.CreateTable(
                name: "DiscoveryRequirements",
                columns: table => new
                {
                    RequirementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EvidenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequiredEvidenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscoveryRequirements", x => x.RequirementId);
                });

            migrationBuilder.CreateTable(
                name: "Evidences",
                columns: table => new
                {
                    EvidenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    LocationFound = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsImportant = table.Column<bool>(type: "bit", nullable: false)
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
