using TechChallengeWorkshop.Application.Features.Vehicles;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Customers;

public sealed record CustomerResult(
    Guid Id,
    string Name,
    DocumentTypeEnum DocumentType,
    string DocumentNumber,
    string Phone,
    string Email,
    DateTime RegistrationDate,
    IReadOnlyList<VehicleResult> Vehicles);
