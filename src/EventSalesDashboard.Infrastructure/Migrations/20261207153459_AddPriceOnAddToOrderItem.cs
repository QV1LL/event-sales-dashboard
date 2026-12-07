using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventSalesDashboard.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceOnAddToOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PriceOnAdd",
                table: "OrderItems",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceOnAdd",
                table: "OrderItems");
        }
    }
}
