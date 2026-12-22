using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities
{
    public partial class Vehicle : Entity
    {
        public string LicensePlate { get; private set; } = null!;
        public string Model { get; private set; } = null!;
        public string Manufacturer { get; private set; } = null!;
        public int Year { get; private set; }
        public DateTime RegistrationDate { get; private set; }
        private Vehicle()
        {
        }
        public Vehicle(string licensePlate, string model, string manufacturer, int year)
        {
            if (string.IsNullOrWhiteSpace(licensePlate)) throw new EmptyVehicleLicensePlateException();
            if (!IsValidLicensePlate(licensePlate)) throw new InvalidVehicleLicensePlateException();
            if (string.IsNullOrWhiteSpace(model)) throw new EmptyVehicleModelException();
            if (string.IsNullOrWhiteSpace(manufacturer)) throw new EmptyVehicleManufacturerException();
            if (year < 1886 || year > DateTime.UtcNow.Year + 1) throw new InvalidVehicleYearException();
            LicensePlate = licensePlate.ToUpperInvariant();
            Model = model;
            Manufacturer = manufacturer;
            Year = year;
            RegistrationDate = DateTime.UtcNow;
        }
        private static bool IsValidLicensePlate(string licensePlate)
        {
            var normalizedLicensePlate = NonAlphanumericRegex().Replace(licensePlate, string.Empty).ToUpperInvariant();
            return LicensePlateFormatRegex().IsMatch(normalizedLicensePlate);
        }
        [GeneratedRegex(@"[^A-Za-z0-9]")]
        private static partial Regex NonAlphanumericRegex();
        [GeneratedRegex(@"^[A-Z]{3}[0-9]{4}$")]
        private static partial Regex LicensePlateFormatRegex();
    }
}