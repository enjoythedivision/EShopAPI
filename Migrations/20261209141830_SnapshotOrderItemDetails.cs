using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EshopAPI.Migrations
{
    public partial class SnapshotOrderItemDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProductTitle",
                table: "OrderItems",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductArtist",
                table: "OrderItems",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Preserve existing item details before removing the product reference.
            // UnitPrice and Quantity already contain purchase-time values.
            migrationBuilder.Sql("""
                UPDATE "OrderItems" AS item
                SET "ProductTitle" = product."Title",
                    "ProductArtist" = product."Artist"
                FROM "Products" AS product
                WHERE item."ProductId" = product."Id";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_OrderItems_Products_ProductId",
                table: "OrderItems");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ProductId",
                table: "OrderItems");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "Product references cannot be reconstructed from order item snapshots. " +
                "Restore a database backup to return to the previous schema.");
        }
    }
}
