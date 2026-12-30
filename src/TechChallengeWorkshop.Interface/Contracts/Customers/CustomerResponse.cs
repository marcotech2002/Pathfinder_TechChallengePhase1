using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Vehicles;

namespace TechChallengeWorkshop.Interface.Contracts.Customers;

public sealed record CustomerResponse(
    Guid Id,
    string Name,
    DocumentTypeEnum DocumentType,
    string DocumentNumber,
    string Phone,
    string Email,
    DateTime RegistrationDate,
    IReadOnlyList<VehicleResponse> Vehicles);
