using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "estoque" in the ERD: id_peca_insumo FK UK, quantities NUMERIC(10,3) with CHECK >= 0,
// quantidade_reservada <= quantidade_fisica, quantidade_disponivel as a generated column
public sealed class InventoryBalanceConfiguration : IEntityTypeConfiguration<InventoryBalance>
{
    // UnitOfWork recognizes the index by name when two operations create the same record
    public const string UniqueItemIndexName = "UX_InventoryBalances_PartConsumableId";

    public void Configure(EntityTypeBuilder<InventoryBalance> builder)
    {
        builder.ToTable("inventory_balances", table =>
        {
            table.HasCheckConstraint("CK_InventoryBalances_PhysicalQuantity", "physical_quantity >= 0");
            table.HasCheckConstraint("CK_InventoryBalances_ReservedQuantity", "reserved_quantity >= 0");
            table.HasCheckConstraint("CK_InventoryBalances_MinimumStock", "minimum_stock >= 0");
            table.HasCheckConstraint(
                "CK_InventoryBalances_ReservedNotAbovePhysical",
                "reserved_quantity <= physical_quantity");
        });

        builder.HasKey(balance => balance.Id);

        builder.Property(balance => balance.PartConsumableId)
            .IsRequired();

        builder.HasIndex(balance => balance.PartConsumableId)
            .IsUnique()
            .HasDatabaseName(UniqueItemIndexName);

        // Concurrency tokens: an update only succeeds if both quantities are still the ones that were read.
        // Without them, two simultaneous withdrawals would overwrite each other
        builder.Property(balance => balance.PhysicalQuantity)
            .IsConcurrencyToken()
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .IsRequired();

        builder.Property(balance => balance.ReservedQuantity)
            .IsConcurrencyToken()
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .IsRequired();

        // The database calculates it; EF never sends a value for it.
        // It is a virtual column: the MySQL provider ignores the "stored" option
        builder.Property(balance => balance.AvailableQuantity)
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .HasComputedColumnSql("physical_quantity - reserved_quantity")
            .IsRequired();

        builder.Property(balance => balance.MinimumStock)
            .HasConversion(quantity => quantity.Value, value => new Quantity(value))
            .HasPrecision(10, 3)
            .IsRequired();

        // Restrict: items are deactivated, never deleted, so a balance cannot lose its item
        builder.HasOne<PartConsumable>()
            .WithOne()
            .HasForeignKey<InventoryBalance>(balance => balance.PartConsumableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
