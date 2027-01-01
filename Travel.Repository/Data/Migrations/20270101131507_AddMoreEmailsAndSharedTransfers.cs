using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Travel.Repository.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreEmailsAndSharedTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Renamed, not dropped and re-added: second emails already saved become the first extra one.
            migrationBuilder.RenameColumn(
                name: "GuestSecondEmail",
                table: "Bookings",
                newName: "GuestMoreEmails");

            migrationBuilder.AlterColumn<string>(
                name: "GuestMoreEmails",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TransferId",
                table: "InternalMovements",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransferId",
                table: "InternalMovements");

            // Only the first extra address fits the old column.
            migrationBuilder.Sql(
                "UPDATE Bookings SET GuestMoreEmails = LEFT(GuestMoreEmails, CHARINDEX(CHAR(10), GuestMoreEmails + CHAR(10)) - 1) " +
                "WHERE GuestMoreEmails IS NOT NULL");

            migrationBuilder.AlterColumn<string>(
                name: "GuestMoreEmails",
                table: "Bookings",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "GuestMoreEmails",
                table: "Bookings",
                newName: "GuestSecondEmail");
        }
    }
}
