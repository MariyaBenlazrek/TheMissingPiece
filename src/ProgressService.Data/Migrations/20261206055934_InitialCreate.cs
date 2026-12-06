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
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvestigationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerSubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TotalEvidence = table.Column<int>(type: "integer", nullable: false),
                    TotalSuspects = table.Column<int>(type: "integer", nullable: false),
                    TotalClues = table.Column<int>(type: "integer", nullable: false),
                    EvidenceDiscovered = table.Column<int>(type: "integer", nullable: false),
                    SuspectsInterviewed = table.Column<int>(type: "integer", nullable: false),
                    CluesFound = table.Column<int>(type: "integer", nullable: false),
                    Culprit = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Motive = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AccusedCulprit = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    AccusedMotive = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvestigationProgress", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GuessAttempt",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    SuspectName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    ProgressId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuessAttempt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuessAttempt_InvestigationProgress_ProgressId",
                        column: x => x.ProgressId,
                        principalTable: "InvestigationProgress",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GuessAttempt_ProgressId",
                table: "GuessAttempt",
                column: "ProgressId");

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
                name: "GuessAttempt");

            migrationBuilder.DropTable(
                name: "InvestigationProgress");
        }
    }
}
