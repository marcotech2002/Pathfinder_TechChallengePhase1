using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities
{
    // Named CatalogService because "Service" already means Domain/Application Service in DDD
    public class CatalogService : Entity
    {
        public const int NameMaxLength = 120;
        public const int DescriptionMaxLength = 500;

        public string Name { get; private set; } = null!;
        public string? Description { get; private set; }
        public Money Price { get; private set; } = null!;
        public int EstimatedTimeInMinutes { get; private set; }

        // Column "ativo" in the ERD. A removed service is only deactivated, never deleted,
        // so quotes and work orders that reference it keep their history
        public bool IsActive { get; private set; }

        private CatalogService()
        {
        }

        public CatalogService(string name, string? description, Money price, int estimatedTimeInMinutes)
        {
            SetDetails(name, description, price, estimatedTimeInMinutes);
            IsActive = true;
        }

        // Removes the service from the catalog: it leaves the listing and the lookup, but the record stays
        public void Deactivate() => IsActive = false;

        // Brings a removed service back with the same identifier and data, so its name does not stay locked
        public void Reactivate() => IsActive = true;

        // The identifier never changes. Quotes already issued keep their own copy of the price,
        // so an update here must not (and does not) rewrite them
        public void Update(string name, string? description, Money price, int estimatedTimeInMinutes)
        {
            SetDetails(name, description, price, estimatedTimeInMinutes);
        }

        // Validates everything before assigning, so an invalid update leaves the service unchanged
        private void SetDetails(string name, string? description, Money price, int estimatedTimeInMinutes)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new EmptyCatalogServiceNameException();

            var trimmedName = name.Trim();
            var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (trimmedName.Length > NameMaxLength)
                throw new CatalogServiceNameTooLongException(NameMaxLength);
            if (trimmedDescription?.Length > DescriptionMaxLength)
                throw new CatalogServiceDescriptionTooLongException(DescriptionMaxLength);
            if (price is null || price.Amount <= 0) throw new InvalidCatalogServicePriceException();
            if (estimatedTimeInMinutes <= 0) throw new InvalidCatalogServiceEstimatedTimeException();

            Name = trimmedName;
            Description = trimmedDescription;
            Price = price;
            EstimatedTimeInMinutes = estimatedTimeInMinutes;
        }
    }
}
