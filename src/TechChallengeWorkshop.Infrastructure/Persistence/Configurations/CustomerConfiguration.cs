using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("Customers");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.OwnsOne(c => c.Document, document =>
            {
                document.Property(d => d.Number)
                    .HasColumnName("DocumentNumber")
                    .HasMaxLength(14)
                    .IsRequired();

                document.Property(d => d.Type)
                    .HasColumnName("DocumentType")
                    .HasConversion<int>()
                    .IsRequired();

                document.HasIndex(d => new { d.Type, d.Number })
                    .IsUnique()
                    .HasDatabaseName("UX_Customers_DocumentType_DocumentNumber");
            });

            builder.Property(c => c.Phone)
                .IsRequired()
                .HasMaxLength(15);

            builder.Property(c => c.Email)
                .IsRequired()
                .HasMaxLength(254);

            builder.HasIndex(c => c.Email)
                .IsUnique()
                .HasDatabaseName("UX_Customers_Email");

            builder.Property(c => c.RegistrationDate)
                .IsRequired();
        }
    }
}
