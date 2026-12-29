using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechChallengeWorkshop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventory_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    part_consumable_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    responsible_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    type = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    occurred_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    reason = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventory_movements", x => x.id);
                    table.CheckConstraint("CK_InventoryMovements_Quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_inventory_movements_parts_consumables_part_consumable_id",
                        column: x => x.part_consumable_id,
                        principalTable: "parts_consumables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_movements_users_responsible_id",
                        column: x => x.responsible_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_movements_responsible_id",
                table: "inventory_movements",
                column: "responsible_id");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_PartConsumableId_OccurredAt",
                table: "inventory_movements",
                columns: new[] { "part_consumable_id", "occurred_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_movements");
        }
    }
}
