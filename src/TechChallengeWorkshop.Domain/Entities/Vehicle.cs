using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "veiculo" in the ERD. The customer cannot change after registration
public sealed class Vehicle : Entity
{
    public const int BrandMaxLength = 60;
    public const int ModelMaxLength = 80;

    // The first car (Benz Patent-Motorwagen) dates from 1886
    public const int MinYear = 1886;

    // Next year's models are already sold at the end of the current year
    public static int MaxYear => DateTime.UtcNow.Year + 1;

    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;

    public Plate LicensePlate { get; private set; } = null!;

    public string Brand { get; private set; } = null!;

    public string Model { get; private set; } = null!;

    public int Year { get; private set; }

    private Vehicle()
    {
    }

    public Vehicle(Guid customerId, Plate licensePlate, string brand, string model, int year)
    {
        if (customerId == Guid.Empty)
        {
            throw new CustomerNotIdentifiedException();
        }

        CustomerId = customerId;
        SetDetails(licensePlate, brand, model, year);
    }

    public void Update(Plate licensePlate, string brand, string model, int year) =>
        SetDetails(licensePlate, brand, model, year);

    private void SetDetails(Plate licensePlate, string brand, string model, int year)
    {
        ArgumentNullException.ThrowIfNull(licensePlate);

        var trimmedBrand = brand?.Trim();
        if (string.IsNullOrEmpty(trimmedBrand))
        {
            throw new EmptyVehicleBrandException();
        }

        if (trimmedBrand.Length > BrandMaxLength)
        {
            throw new VehicleBrandTooLongException(BrandMaxLength);
        }

        var trimmedModel = model?.Trim();
        if (string.IsNullOrEmpty(trimmedModel))
        {
            throw new EmptyVehicleModelException();
        }

        if (trimmedModel.Length > ModelMaxLength)
        {
            throw new VehicleModelTooLongException(ModelMaxLength);
        }

        var maxYear = MaxYear;
        if (year < MinYear || year > maxYear)
        {
            throw new InvalidVehicleYearException(MinYear, maxYear);
        }

        LicensePlate = licensePlate;
        Brand = trimmedBrand;
        Model = trimmedModel;
        Year = year;
    }
}
