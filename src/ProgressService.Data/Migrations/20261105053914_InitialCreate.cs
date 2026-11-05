using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProgressService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvestigationProgress",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvestigationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OwnerSubject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    TotalEvidence = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalSuspects = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalClues = table.Column<int>(type: "INTEGER", nullable: false),
                    EvidenceDiscovered = table.Column<int>(type: "INTEGER", nullable: false),
                    SuspectsInterviewed = table.Column<int>(type: "INTEGER", nullable: false),
                    CluesFound = table.Column<int>(type: "INTEGER", nullable: false),
                    Culprit = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Motive = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    AccusedCulprit = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    AccusedMotive = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvestigationProgress", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvestigationProgress_InvestigationId",
                table: "InvestigationProgress",
                column: "InvestigationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvestigationProgress");
        }
    }
}
