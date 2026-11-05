using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterviewService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InterviewSession",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InvestigationId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SuspectId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SuspectName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OwnerSubject = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    BotpressConversationId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewSession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InterviewMessage",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Speaker = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Text = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InterviewMessage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InterviewMessage_InterviewSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "InterviewSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InterviewMessage_SessionId",
                table: "InterviewMessage",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_InterviewSession_InvestigationId_SuspectId",
                table: "InterviewSession",
                columns: new[] { "InvestigationId", "SuspectId" },
                unique: true,
                filter: "Status = 'InProgress'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InterviewMessage");

            migrationBuilder.DropTable(
                name: "InterviewSession");
        }
    }
}
