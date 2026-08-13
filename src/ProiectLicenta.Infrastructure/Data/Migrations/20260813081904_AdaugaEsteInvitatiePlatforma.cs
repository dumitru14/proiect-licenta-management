using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProiectLicenta.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaugaEsteInvitatiePlatforma : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsteInvitatiePlatforma",
                table: "Invitatii",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EsteInvitatiePlatforma",
                table: "Invitatii");
        }
    }
}
