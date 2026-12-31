using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechChallengeWorkshop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceOrderStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_order_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    service_order_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    previous_status = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<int>(type: "int", nullable: false),
                    changed_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    responsible_id = table.Column<Guid>(type: "char(36)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_order_status_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_service_order_status_history_service_orders_service_order_id",
                        column: x => x.service_order_id,
                        principalTable: "service_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_service_order_status_history_users_responsible_id",
                        column: x => x.responsible_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_service_order_status_history_responsible_id",
                table: "service_order_status_history",
                column: "responsible_id");

            migrationBuilder.CreateIndex(
                name: "ix_service_order_status_history_service_order_id_changed_at",
                table: "service_order_status_history",
                columns: new[] { "service_order_id", "changed_at" });

            migrationBuilder.Sql(
                """
                INSERT INTO service_order_status_history (id, service_order_id, previous_status, status, changed_at, responsible_id)
                SELECT UUID(), id, NULL, status, opened_at, responsible_id
                FROM service_orders;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_order_status_history");
        }
    }
}
