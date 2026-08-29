using Microsoft.EntityFrameworkCore.Migrations;

namespace PaymentService.Infrastructure.Data.Migrations;

/// <summary>
/// Initial migration: Create Transactions table
/// </summary>
public partial class Migration001_CreateTransactionsTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Transactions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TerminalNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                RedirectUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ReservationNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Token = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Rrn = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                AppCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Transactions", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_Token",
            table: "Transactions",
            column: "Token",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_Status",
            table: "Transactions",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_CreatedAt",
            table: "Transactions",
            column: "CreatedAt");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Transactions");
    }
}
