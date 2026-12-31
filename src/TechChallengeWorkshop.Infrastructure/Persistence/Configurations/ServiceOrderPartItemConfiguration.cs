using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "os_peca_insumo" in the ERD: id_ordem_servico FK, id_peca_insumo FK, id_orcamento (optional),
// quantidade NUMERIC(10,3), preco_unitario NUMERIC(12,2).
// id_orcamento gets its foreign key when the quotes table exists (issues #22 and #23)
public sealed class ServiceOrderPartItemConfiguration : IEntityTypeConfiguration<ServiceOrderPartItem>
{
    public void Configure(EntityTypeBuilder<ServiceOrderPartItem> builder)
    {
        builder.ToTable("service_order_parts", table =>
        {
            table.HasCheckConstraint("CK_ServiceOrderParts_Quantity", "quantity > 0");
            table.HasCheckConstraint("CK_ServiceOrderParts_UnitPrice", "unit_price >= 0");
        });

        builder.HasKey(item => item.Id);

        // The domain creates the identifier. Without this, EF would take a new item added to the
        // order's collection for an existing row and try to update it instead of inserting it
        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.Quantity)
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .IsRequired();

        builder.Property(item => item.UnitPrice)
            .HasConversion(price => price.Amount, amount => new Money(amount))
            .HasPrecision(12, 2)
            .IsRequired();

        // A part or consumable appears once per order (the domain also rejects duplicates)
        builder.HasIndex(item => new { item.ServiceOrderId, item.PartConsumableId })
            .IsUnique()
            .HasDatabaseName("UX_ServiceOrderParts_ServiceOrderId_PartConsumableId");

        // Restrict: parts and consumables are deactivated, never deleted, so the item keeps its part
        builder.HasOne<PartConsumable>()
            .WithMany()
            .HasForeignKey(item => item.PartConsumableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
