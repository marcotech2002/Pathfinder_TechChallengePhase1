using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Application.Features.Customers.CreateCustomer
{
    public sealed record CreateCustomerCommand(
        string Name,
        DocumentTypeEnum DocumentType,
        string DocumentNumber,
        string Phone,
        string Email
    );
}
