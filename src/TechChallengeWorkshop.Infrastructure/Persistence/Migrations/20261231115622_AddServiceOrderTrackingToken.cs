using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechChallengeWorkshop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceOrderTrackingToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tracking_token_hash",
                table: "service_orders",
                type: "char(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "UX_ServiceOrders_TrackingTokenHash",
                table: "service_orders",
                column: "tracking_token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ServiceOrders_TrackingTokenHash",
                table: "service_orders");

            migrationBuilder.DropColumn(
                name: "tracking_token_hash",
                table: "service_orders");
        }
    }
}
