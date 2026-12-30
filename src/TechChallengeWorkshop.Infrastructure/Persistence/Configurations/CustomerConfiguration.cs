using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations
{
    public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
    {
        public void Configure(EntityTypeBuilder<Customer> builder)
        {
            builder.ToTable("customers");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.OwnsOne(c => c.Document, document =>
            {
                document.Property(d => d.Number)
                    .HasColumnName("document_number")
                    .HasMaxLength(14)
                    .IsRequired();

                document.Property(d => d.Type)
                    .HasColumnName("document_type")
                    .HasConversion<int>()
                    .IsRequired();

                document.HasIndex(d => new { d.Type, d.Number })
                    .IsUnique()
                    .HasDatabaseName("UX_Customers_DocumentType_DocumentNumber");
            });

            builder.Property(c => c.Phone)
                .IsRequired()
                .HasMaxLength(16);

            builder.Property(c => c.Email)
                .IsRequired()
                .HasMaxLength(254);

            builder.HasIndex(c => c.Email)
                .IsUnique()
                .HasDatabaseName("UX_Customers_Email");

            builder.Property(c => c.RegistrationDate)
                .IsRequired();

            // Restrict: a customer with vehicles cannot be deleted (CustomerHasDependenciesException, HTTP 409)
            builder.HasMany(customer => customer.Vehicles)
                .WithOne()
                .HasForeignKey(vehicle => vehicle.CustomerId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder.Navigation(customer => customer.Vehicles)
                .HasField("_vehicles")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        }
    }
}
