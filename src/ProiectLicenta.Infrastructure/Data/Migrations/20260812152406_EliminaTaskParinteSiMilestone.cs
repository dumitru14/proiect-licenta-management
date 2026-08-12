using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class EliminaTaskParinteSiMilestone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taskuri_Taskuri_ParentTaskId",
                table: "Taskuri");

            migrationBuilder.DropIndex(
                name: "IX_Taskuri_ParentTaskId",
                table: "Taskuri");

            migrationBuilder.DropColumn(
                name: "EsteMilestone",
                table: "Taskuri");

            migrationBuilder.DropColumn(
                name: "ParentTaskId",
                table: "Taskuri");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsteMilestone",
                table: "Taskuri",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentTaskId",
                table: "Taskuri",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taskuri_ParentTaskId",
                table: "Taskuri",
                column: "ParentTaskId");

            migrationBuilder.AddForeignKey(
                name: "FK_Taskuri_Taskuri_ParentTaskId",
                table: "Taskuri",
                column: "ParentTaskId",
                principalTable: "Taskuri",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
