using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SaigonBite.Web.Migrations
{
    /// <inheritdoc />
    public partial class TodoFeatureExt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AddressLine",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "HomeDistrict",
                table: "Users",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ShipperAvailability",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "ShipperTip",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedShipperId",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoAcceptOrders",
                table: "Hubs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Hubs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PrimaryDistrict",
                table: "Hubs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Tagline",
                table: "Hubs",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FromUserId = table.Column<int>(type: "int", nullable: false),
                    ToUserId = table.Column<int>(type: "int", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatMessages_Users_FromUserId",
                        column: x => x.FromUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChatMessages_Users_ToUserId",
                        column: x => x.ToUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HubFavorites",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    HubId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HubFavorites", x => new { x.UserId, x.HubId });
                    table.ForeignKey(
                        name: "FK_HubFavorites_Hubs_HubId",
                        column: x => x.HubId,
                        principalTable: "Hubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HubFavorites_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HubMenuStocks",
                columns: table => new
                {
                    HubId = table.Column<int>(type: "int", nullable: false),
                    MenuItemId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HubMenuStocks", x => new { x.HubId, x.MenuItemId });
                    table.ForeignKey(
                        name: "FK_HubMenuStocks_Hubs_HubId",
                        column: x => x.HubId,
                        principalTable: "Hubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HubMenuStocks_MenuItems_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "MenuItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HubReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    HubId = table.Column<int>(type: "int", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HubReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HubReviews_Hubs_HubId",
                        column: x => x.HubId,
                        principalTable: "Hubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HubReviews_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HubReviews_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HubVoucherHints",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HubId = table.Column<int>(type: "int", nullable: false),
                    VoucherId = table.Column<int>(type: "int", nullable: false),
                    HintText = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HubVoucherHints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HubVoucherHints_Hubs_HubId",
                        column: x => x.HubId,
                        principalTable: "Hubs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HubVoucherHints_Vouchers_VoucherId",
                        column: x => x.VoucherId,
                        principalTable: "Vouchers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupportRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AdminReply = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsClosed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RepliedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportRequests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserFriends",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    FriendUserId = table.Column<int>(type: "int", nullable: false),
                    IsAccepted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserFriends", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserFriends_Users_FriendUserId",
                        column: x => x.FriendUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserFriends_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "HubMenuStocks",
                columns: new[] { "HubId", "MenuItemId", "Quantity" },
                values: new object[,]
                {
                    { 1, 1, 50 },
                    { 1, 2, 50 },
                    { 1, 3, 80 },
                    { 1, 4, 80 },
                    { 1, 5, 40 },
                    { 1, 6, 40 },
                    { 2, 1, 50 },
                    { 2, 2, 50 },
                    { 2, 3, 80 },
                    { 2, 4, 80 },
                    { 3, 1, 50 },
                    { 3, 5, 40 },
                    { 3, 6, 40 }
                });

            migrationBuilder.InsertData(
                table: "HubVoucherHints",
                columns: new[] { "Id", "HintText", "HubId", "VoucherId" },
                values: new object[,]
                {
                    { 1, "Try P10 for 10% off noodles", 1, 1 },
                    { 2, "F60 saves 60,000 ₫ on rice bowls", 2, 2 }
                });

            migrationBuilder.UpdateData(
                table: "Hubs",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AutoAcceptOrders", "Description", "PrimaryDistrict", "Tagline" },
                values: new object[] { false, "Central cloud kitchen for District 1.", "District 1", "Heart of the city" });

            migrationBuilder.UpdateData(
                table: "Hubs",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AutoAcceptOrders", "Description", "PrimaryDistrict", "Tagline" },
                values: new object[] { false, "Serving Binh Thanh and nearby districts.", "Binh Thanh", "Riverside flavors" });

            migrationBuilder.UpdateData(
                table: "Hubs",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AutoAcceptOrders", "Description", "PrimaryDistrict", "Tagline" },
                values: new object[] { false, "Fast delivery across Thu Duc.", "Thu Duc", "Eastern hub" });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "AddressLine", "AvatarUrl", "DisplayName", "HomeDistrict", "ShipperAvailability" },
                values: new object[] { "", "", "", "", 0 });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_SuggestedShipperId",
                table: "Orders",
                column: "SuggestedShipperId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_FromUserId",
                table: "ChatMessages",
                column: "FromUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ToUserId",
                table: "ChatMessages",
                column: "ToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_HubFavorites_HubId",
                table: "HubFavorites",
                column: "HubId");

            migrationBuilder.CreateIndex(
                name: "IX_HubMenuStocks_MenuItemId",
                table: "HubMenuStocks",
                column: "MenuItemId");

            migrationBuilder.CreateIndex(
                name: "IX_HubReviews_HubId",
                table: "HubReviews",
                column: "HubId");

            migrationBuilder.CreateIndex(
                name: "IX_HubReviews_OrderId",
                table: "HubReviews",
                column: "OrderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HubReviews_UserId",
                table: "HubReviews",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_HubVoucherHints_HubId",
                table: "HubVoucherHints",
                column: "HubId");

            migrationBuilder.CreateIndex(
                name: "IX_HubVoucherHints_VoucherId",
                table: "HubVoucherHints",
                column: "VoucherId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportRequests_UserId",
                table: "SupportRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserFriends_FriendUserId",
                table: "UserFriends",
                column: "FriendUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserFriends_UserId_FriendUserId",
                table: "UserFriends",
                columns: new[] { "UserId", "FriendUserId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_SuggestedShipperId",
                table: "Orders",
                column: "SuggestedShipperId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_SuggestedShipperId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "HubFavorites");

            migrationBuilder.DropTable(
                name: "HubMenuStocks");

            migrationBuilder.DropTable(
                name: "HubReviews");

            migrationBuilder.DropTable(
                name: "HubVoucherHints");

            migrationBuilder.DropTable(
                name: "SupportRequests");

            migrationBuilder.DropTable(
                name: "UserFriends");

            migrationBuilder.DropIndex(
                name: "IX_Orders_SuggestedShipperId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AddressLine",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "DisplayName",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "HomeDistrict",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ShipperAvailability",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ShipperTip",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SuggestedShipperId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AutoAcceptOrders",
                table: "Hubs");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Hubs");

            migrationBuilder.DropColumn(
                name: "PrimaryDistrict",
                table: "Hubs");

            migrationBuilder.DropColumn(
                name: "Tagline",
                table: "Hubs");
        }
    }
}
