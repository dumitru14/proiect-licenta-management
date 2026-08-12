using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaugaProiectIdPeAuditLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProiectId",
                table: "JurnaleAudit",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_JurnaleAudit_ProiectId",
                table: "JurnaleAudit",
                column: "ProiectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JurnaleAudit_ProiectId",
                table: "JurnaleAudit");

            migrationBuilder.DropColumn(
                name: "ProiectId",
                table: "JurnaleAudit");
        }
    }
}
