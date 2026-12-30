using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Travel.Repository.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionGuest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nullable with no backfill: existing payments stay on the booking, assigned to nobody.
            migrationBuilder.AddColumn<int>(
                name: "GuestId",
                table: "BookingTransactions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookingTransactions_GuestId",
                table: "BookingTransactions",
                column: "GuestId");

            migrationBuilder.AddForeignKey(
                name: "FK_BookingTransactions_BookingGuests_GuestId",
                table: "BookingTransactions",
                column: "GuestId",
                principalTable: "BookingGuests",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BookingTransactions_BookingGuests_GuestId",
                table: "BookingTransactions");

            migrationBuilder.DropIndex(
                name: "IX_BookingTransactions_GuestId",
                table: "BookingTransactions");

            migrationBuilder.DropColumn(
                name: "GuestId",
                table: "BookingTransactions");
        }
    }
}
