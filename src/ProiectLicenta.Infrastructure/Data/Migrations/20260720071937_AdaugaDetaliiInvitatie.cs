using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaugaDetaliiInvitatie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Nume",
                table: "Invitatii",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Prenume",
                table: "Invitatii",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ProiectId",
                table: "Invitatii",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RolProiect",
                table: "Invitatii",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invitatii_ProiectId",
                table: "Invitatii",
                column: "ProiectId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invitatii_Proiecte_ProiectId",
                table: "Invitatii",
                column: "ProiectId",
                principalTable: "Proiecte",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invitatii_Proiecte_ProiectId",
                table: "Invitatii");

            migrationBuilder.DropIndex(
                name: "IX_Invitatii_ProiectId",
                table: "Invitatii");

            migrationBuilder.DropColumn(
                name: "Nume",
                table: "Invitatii");

            migrationBuilder.DropColumn(
                name: "Prenume",
                table: "Invitatii");

            migrationBuilder.DropColumn(
                name: "ProiectId",
                table: "Invitatii");

            migrationBuilder.DropColumn(
                name: "RolProiect",
                table: "Invitatii");
        }
    }
}
