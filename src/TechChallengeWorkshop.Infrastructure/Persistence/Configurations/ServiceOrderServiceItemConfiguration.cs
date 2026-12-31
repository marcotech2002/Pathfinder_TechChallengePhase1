using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "os_servico" in the ERD: id_ordem_servico FK, id_servico FK, id_orcamento (optional),
// quantidade SMALLINT, preco_unitario NUMERIC(12,2), data_criacao.
// id_responsavel, data_inicio and data_fim are left for the execution issues.
// id_orcamento gets its foreign key when the quotes table exists (issues #22 and #23)
public sealed class ServiceOrderServiceItemConfiguration : IEntityTypeConfiguration<ServiceOrderServiceItem>
{
    public void Configure(EntityTypeBuilder<ServiceOrderServiceItem> builder)
    {
        builder.ToTable("service_order_services", table =>
        {
            table.HasCheckConstraint("CK_ServiceOrderServices_Quantity", "quantity > 0");
            table.HasCheckConstraint("CK_ServiceOrderServices_UnitPrice", "unit_price >= 0");
        });

        builder.HasKey(item => item.Id);

        // The domain creates the identifier. Without this, EF would take a new item added to the
        // order's collection for an existing row and try to update it instead of inserting it
        builder.Property(item => item.Id)
            .ValueGeneratedNever();

        builder.Property(item => item.Quantity)
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(item => item.UnitPrice)
            .HasConversion(price => price.Amount, amount => new Money(amount))
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(item => item.CreatedAt)
            .HasConversion(
                createdAt => createdAt,
                createdAt => DateTime.SpecifyKind(createdAt, DateTimeKind.Utc))
            .IsRequired();

        // A service appears once per order (the domain also rejects duplicates)
        builder.HasIndex(item => new { item.ServiceOrderId, item.CatalogServiceId })
            .IsUnique()
            .HasDatabaseName("UX_ServiceOrderServices_ServiceOrderId_CatalogServiceId");

        // Restrict: catalog services are deactivated, never deleted, so the item keeps its service
        builder.HasOne<CatalogService>()
            .WithMany()
            .HasForeignKey(item => item.CatalogServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
