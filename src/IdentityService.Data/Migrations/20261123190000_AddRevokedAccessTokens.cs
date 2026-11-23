using System;
using IdentityService.Data.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Data.Migrations;

[DbContext(typeof(IdentityDbContext))]
[Migration("20261123190000_AddRevokedAccessTokens")]
public class AddRevokedAccessTokens : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RevokedTokens",
            columns: table => new
            {
                Jti = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevokedTokens", x => x.Jti);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "RevokedTokens");
    }
}
