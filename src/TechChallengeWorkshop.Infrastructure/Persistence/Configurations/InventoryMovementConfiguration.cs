using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "movimentacao_estoque" in the ERD. "responsavel" is the signed-in user, as in the service orders.
// id_ordem_servico is left for the integration with the service orders
public sealed class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.ToTable("inventory_movements", table =>
            table.HasCheckConstraint("CK_InventoryMovements_Quantity", "quantity > 0"));

        builder.HasKey(movement => movement.Id);

        builder.Property(movement => movement.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(movement => movement.Quantity)
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .IsRequired();

        builder.Property(movement => movement.OccurredAt)
            .HasConversion(
                occurredAt => occurredAt,
                occurredAt => DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc))
            .IsRequired();

        builder.Property(movement => movement.Reason)
            .HasMaxLength(InventoryMovement.ReasonMaxLength)
            .IsRequired();

        // The history is read by item, in date order
        builder.HasIndex(movement => new { movement.PartConsumableId, movement.OccurredAt })
            .HasDatabaseName("IX_InventoryMovements_PartConsumableId_OccurredAt");

        // Restrict: the history keeps its item and its responsible user
        builder.HasOne<PartConsumable>()
            .WithMany()
            .HasForeignKey(movement => movement.PartConsumableId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(movement => movement.ResponsibleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
