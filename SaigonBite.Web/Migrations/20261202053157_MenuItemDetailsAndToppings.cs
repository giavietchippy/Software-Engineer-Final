using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SaigonBite.Web.Migrations
{
    /// <inheritdoc />
    public partial class MenuItemDetailsAndToppings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "MenuItems",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "MenuItemToppings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MenuItemId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ExtraPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuItemToppings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuItemToppings_MenuItems_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "MenuItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderLineToppings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderLineId = table.Column<int>(type: "int", nullable: false),
                    MenuItemToppingId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ExtraPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderLineToppings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderLineToppings_OrderLines_OrderLineId",
                        column: x => x.OrderLineId,
                        principalTable: "OrderLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "MenuItemToppings",
                columns: new[] { "Id", "ExtraPrice", "MenuItemId", "Name", "SortOrder" },
                values: new object[,]
                {
                    { 1, 15000m, 1, "Extra beef", 1 },
                    { 2, 12000m, 1, "Beef tendon", 2 },
                    { 3, 10000m, 1, "Large portion", 3 },
                    { 4, 8000m, 2, "Extra fried egg", 1 },
                    { 5, 20000m, 2, "Grilled ribs", 2 },
                    { 6, 0m, 3, "Less ice", 1 },
                    { 7, 10000m, 3, "Extra espresso shot", 2 },
                    { 8, 0m, 4, "Less ice", 1 },
                    { 9, 5000m, 5, "Extra coconut", 1 },
                    { 10, 5000m, 6, "Extra toppings", 1 }
                });

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 1,
                column: "Description",
                value: "Slow-simmered beef broth, rice noodles, thin beef slices, herbs and lime.");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 2,
                column: "Description",
                value: "Broken rice with grilled pork chop, egg meatloaf, pickled vegetables and fish sauce.");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 3,
                column: "Description",
                value: "Robusta coffee with condensed milk over ice.");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 4,
                column: "Description",
                value: "Strong black Vietnamese coffee, served hot or iced.");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 5,
                column: "Description",
                value: "Three-color dessert with mung beans, jelly and coconut milk.");

            migrationBuilder.UpdateData(
                table: "MenuItems",
                keyColumn: "Id",
                keyValue: 6,
                column: "Description",
                value: "Sweet mung bean pudding with coconut cream and crushed ice.");

            migrationBuilder.CreateIndex(
                name: "IX_MenuItemToppings_MenuItemId",
                table: "MenuItemToppings",
                column: "MenuItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLineToppings_OrderLineId",
                table: "OrderLineToppings",
                column: "OrderLineId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MenuItemToppings");

            migrationBuilder.DropTable(
                name: "OrderLineToppings");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "MenuItems");
        }
    }
}
