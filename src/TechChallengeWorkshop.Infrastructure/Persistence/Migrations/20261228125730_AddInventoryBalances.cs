using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechChallengeWorkshop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventory_balances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    part_consumable_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    physical_quantity = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    available_quantity = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false, computedColumnSql: "physical_quantity - reserved_quantity"),
                    minimum_stock = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_balances", x => x.id);
                    table.CheckConstraint("CK_InventoryBalances_MinimumStock", "minimum_stock >= 0");
                    table.CheckConstraint("CK_InventoryBalances_PhysicalQuantity", "physical_quantity >= 0");
                    table.CheckConstraint("CK_InventoryBalances_ReservedNotAbovePhysical", "reserved_quantity <= physical_quantity");
                    table.CheckConstraint("CK_InventoryBalances_ReservedQuantity", "reserved_quantity >= 0");
                    table.ForeignKey(
                        name: "fk_inventory_balances_parts_consumables_part_consumable_id",
                        column: x => x.part_consumable_id,
                        principalTable: "parts_consumables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "UX_InventoryBalances_PartConsumableId",
                table: "inventory_balances",
                column: "part_consumable_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_balances");
        }
    }
}
