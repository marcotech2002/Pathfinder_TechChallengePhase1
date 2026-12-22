using System;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Vehicles.UpdateVehicle
{
	public sealed record VehicleResult(
		Guid Id,
		Guid CustomerId,
		string LicensePlate,
		string Brand,
		string Model,
		int Year);
}
