using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.Customers;

public sealed record CustomerSummaryResponse(
    Guid Id,
    string Name,
    DocumentTypeEnum DocumentType,
    string DocumentNumber,
    string Phone,
    string Email,
    DateTime RegistrationDate);
