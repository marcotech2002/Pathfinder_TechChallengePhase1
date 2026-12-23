using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Domain.Entities
{
    public partial class Vehicle : Entity
    {
        public Guid CustomerId { get; private set; }

        public Plate LicensePlate { get; private set; } = null!;

        public string Model { get; private set; } = null!;

        public string Manufacturer { get; private set; } = null!;

        public int Year { get; private set; }

        public DateTime RegistrationDate { get; private set; }

        private Vehicle()
        {
        }

        public Vehicle(Guid customerId, Plate licensePlate, string model,string manufacturer, int year)
        {
            if (customerId == Guid.Empty)
            {
                throw new ArgumentException(
                    "O identificador do cliente é obrigatório.",
                    nameof(customerId));
            }

            ArgumentNullException.ThrowIfNull(licensePlate);

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new EmptyVehicleModelException();
            }

            if (string.IsNullOrWhiteSpace(manufacturer))
            {
                throw new EmptyVehicleManufacturerException();
            }

            if (year < 1886 || year > DateTime.UtcNow.Year + 1)
            {
                throw new InvalidVehicleYearException();
            }

            CustomerId = customerId;
            LicensePlate = licensePlate;
            Model = model.Trim();
            Manufacturer = manufacturer.Trim();
            Year = year;
            RegistrationDate = DateTime.UtcNow;
        }

        public void Update(
            Plate licensePlate,
            string model,
            string manufacturer,
            int year)
        {
            ArgumentNullException.ThrowIfNull(licensePlate);

            if (string.IsNullOrWhiteSpace(model))
            {
                throw new EmptyVehicleModelException();
            }

            if (string.IsNullOrWhiteSpace(manufacturer))
            {
                throw new EmptyVehicleManufacturerException();
            }

            if (year < 1886 || year > DateTime.UtcNow.Year + 1)
            {
                throw new InvalidVehicleYearException();
            }

            LicensePlate = licensePlate;
            Model = model.Trim();
            Manufacturer = manufacturer.Trim();
            Year = year;
        }
    }
}