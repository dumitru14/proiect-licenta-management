using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaugaEvenimenteRecurente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GrupRecurentaId",
                table: "EvenimenteCalendar",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvenimenteCalendar_GrupRecurentaId",
                table: "EvenimenteCalendar",
                column: "GrupRecurentaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EvenimenteCalendar_GrupRecurentaId",
                table: "EvenimenteCalendar");

            migrationBuilder.DropColumn(
                name: "GrupRecurentaId",
                table: "EvenimenteCalendar");
        }
    }
}
