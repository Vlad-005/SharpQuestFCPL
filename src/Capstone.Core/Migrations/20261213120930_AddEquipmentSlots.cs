using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Capstone.Core.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EquipmentSlot",
                table: "Items",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEquipped",
                table: "Items",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Items SET EquipmentSlot = 3 WHERE Category = 0;");
            migrationBuilder.Sql("UPDATE Items SET EquipmentSlot = 1 WHERE Category = 1;");

            migrationBuilder.CreateIndex(
                name: "IX_Items_EquipmentSlot",
                table: "Items",
                column: "EquipmentSlot",
                unique: true,
                filter: "\"IsEquipped\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_EquipmentSlot",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "EquipmentSlot",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "IsEquipped",
                table: "Items");
        }
    }
}
