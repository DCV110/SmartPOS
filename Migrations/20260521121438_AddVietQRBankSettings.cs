using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddVietQRBankSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BankAccountName",
                table: "StoreSettings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankAccountNumber",
                table: "StoreSettings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankId",
                table: "StoreSettings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BankAccountName",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "BankAccountNumber",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "BankId",
                table: "StoreSettings");
        }
    }
}
