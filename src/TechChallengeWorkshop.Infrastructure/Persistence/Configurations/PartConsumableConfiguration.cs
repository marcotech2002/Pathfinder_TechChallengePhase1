using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "peca_insumo" in the ERD: codigo VARCHAR(40) UK, nome VARCHAR(120),
// descricao TEXT, tipo, preco NUMERIC(12,2) with CHECK >= 0, ativo BOOLEAN
public sealed class PartConsumableConfiguration : IEntityTypeConfiguration<PartConsumable>
{
    public void Configure(EntityTypeBuilder<PartConsumable> builder)
    {
        builder.ToTable("parts_consumables", table =>
            table.HasCheckConstraint("CK_PartsConsumables_Price", "price >= 0"));

        builder.HasKey(partConsumable => partConsumable.Id);

        builder.Property(partConsumable => partConsumable.Code)
            .HasMaxLength(PartConsumable.CodeMaxLength)
            .IsRequired();

        builder.HasIndex(partConsumable => partConsumable.Code)
            .IsUnique()
            .HasDatabaseName("UX_PartsConsumables_Code");

        builder.Property(partConsumable => partConsumable.Name)
            .HasMaxLength(PartConsumable.NameMaxLength)
            .IsRequired();

        // The length limit is an application rule: the ERD defines the column as TEXT
        builder.Property(partConsumable => partConsumable.Description)
            .HasColumnType("text");

        builder.Property(partConsumable => partConsumable.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(partConsumable => partConsumable.Price)
            .HasConversion(price => price.Amount, amount => new Money(amount))
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(partConsumable => partConsumable.IsActive)
            .IsRequired();
    }
}
