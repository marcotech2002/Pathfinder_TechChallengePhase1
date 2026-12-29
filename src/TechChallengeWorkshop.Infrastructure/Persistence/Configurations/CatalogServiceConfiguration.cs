using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations
{
    public class CatalogServiceConfiguration : IEntityTypeConfiguration<CatalogService>
    {
        public void Configure(EntityTypeBuilder<CatalogService> builder)
        {
            builder.ToTable("catalog_services");

            builder.HasKey(s => s.Id);

            builder.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(CatalogService.NameMaxLength);

            builder.HasIndex(s => s.Name)
                .IsUnique();

            builder.Property(s => s.Description)
                .HasMaxLength(CatalogService.DescriptionMaxLength);

            builder.Property(s => s.Price)
                .HasConversion(price => price.Amount, amount => new Money(amount))
                .HasPrecision(12, 2)
                .IsRequired();

            builder.Property(s => s.EstimatedTimeInMinutes)
                .IsRequired();

            builder.Property(s => s.IsActive)
                .IsRequired();
        }
    }
}
