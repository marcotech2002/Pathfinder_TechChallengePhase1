using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Customers.UpdateCustomer;

public sealed record UpdateCustomerCommand(
    Guid Id,
    string Name,
    DocumentTypeEnum DocumentType,
    string DocumentNumber,
    string Phone,
    string Email);
