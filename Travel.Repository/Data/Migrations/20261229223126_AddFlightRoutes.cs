using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Travel.Repository.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFlightRoutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArrivalFromAirport",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArrivalToAirport",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DepartureFromAirport",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DepartureToAirport",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FromAirport",
                table: "BlockFlights",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ToAirport",
                table: "BlockFlights",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArrivalFromAirport",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ArrivalToAirport",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "DepartureFromAirport",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "DepartureToAirport",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "FromAirport",
                table: "BlockFlights");

            migrationBuilder.DropColumn(
                name: "ToAirport",
                table: "BlockFlights");
        }
    }
}
