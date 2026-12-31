using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechChallengeWorkshop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceOrderDiagnosis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "diagnosis",
                table: "service_orders",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "service_order_parts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    service_order_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    part_consumable_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    quote_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    quantity = table.Column<decimal>(type: "decimal(10,3)", precision: 10, scale: 3, nullable: false),
                    unit_price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_order_parts", x => x.id);
                    table.CheckConstraint("CK_ServiceOrderParts_Quantity", "quantity > 0");
                    table.CheckConstraint("CK_ServiceOrderParts_UnitPrice", "unit_price >= 0");
                    table.ForeignKey(
                        name: "fk_service_order_parts_parts_consumables_part_consumable_id",
                        column: x => x.part_consumable_id,
                        principalTable: "parts_consumables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_order_parts_service_orders_service_order_id",
                        column: x => x.service_order_id,
                        principalTable: "service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "service_order_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    service_order_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    catalog_service_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    quote_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    quantity = table.Column<short>(type: "smallint", nullable: false),
                    unit_price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_order_services", x => x.id);
                    table.CheckConstraint("CK_ServiceOrderServices_Quantity", "quantity > 0");
                    table.CheckConstraint("CK_ServiceOrderServices_UnitPrice", "unit_price >= 0");
                    table.ForeignKey(
                        name: "fk_service_order_services_catalog_services_catalog_service_id",
                        column: x => x.catalog_service_id,
                        principalTable: "catalog_services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_service_order_services_service_orders_service_order_id",
                        column: x => x.service_order_id,
                        principalTable: "service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_service_order_parts_part_consumable_id",
                table: "service_order_parts",
                column: "part_consumable_id");

            migrationBuilder.CreateIndex(
                name: "UX_ServiceOrderParts_ServiceOrderId_PartConsumableId",
                table: "service_order_parts",
                columns: new[] { "service_order_id", "part_consumable_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_service_order_services_catalog_service_id",
                table: "service_order_services",
                column: "catalog_service_id");

            migrationBuilder.CreateIndex(
                name: "UX_ServiceOrderServices_ServiceOrderId_CatalogServiceId",
                table: "service_order_services",
                columns: new[] { "service_order_id", "catalog_service_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_order_parts");

            migrationBuilder.DropTable(
                name: "service_order_services");

            migrationBuilder.DropColumn(
                name: "diagnosis",
                table: "service_orders");
        }
    }
}
