using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medical.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AppointmentCancelledBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "CancelledBy",
                table: "Appointments",
                type: "tinyint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelledBy",
                table: "Appointments");
        }
    }
}
