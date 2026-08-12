using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaugaAsignareMultiplaTaskuri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Taskuri_AspNetUsers_AsignatUtilizatorId",
                table: "Taskuri");

            migrationBuilder.DropIndex(
                name: "IX_Taskuri_AsignatUtilizatorId",
                table: "Taskuri");

            migrationBuilder.DropColumn(
                name: "AsignatUtilizatorId",
                table: "Taskuri");

            migrationBuilder.CreateTable(
                name: "AsignatiTaskuri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaskItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UtilizatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    EsteSters = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsignatiTaskuri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsignatiTaskuri_AspNetUsers_UtilizatorId",
                        column: x => x.UtilizatorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsignatiTaskuri_Taskuri_TaskItemId",
                        column: x => x.TaskItemId,
                        principalTable: "Taskuri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsignatiTaskuri_TaskItemId_UtilizatorId",
                table: "AsignatiTaskuri",
                columns: new[] { "TaskItemId", "UtilizatorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsignatiTaskuri_UtilizatorId",
                table: "AsignatiTaskuri",
                column: "UtilizatorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AsignatiTaskuri");

            migrationBuilder.AddColumn<Guid>(
                name: "AsignatUtilizatorId",
                table: "Taskuri",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Taskuri_AsignatUtilizatorId",
                table: "Taskuri",
                column: "AsignatUtilizatorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Taskuri_AspNetUsers_AsignatUtilizatorId",
                table: "Taskuri",
                column: "AsignatUtilizatorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
