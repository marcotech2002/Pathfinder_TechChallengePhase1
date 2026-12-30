using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Interface.Contracts.Customers
{
    public sealed class UpdateCustomerRequest
    {
        [Required]
        [StringLength(150)]
        public string Name { get; init; } = string.Empty;

        [Required]
        public DocumentUpdateRequest Document { get; init; } = null!;

        [Required]
        [StringLength(30)]
        public string Phone { get; init; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(254)]
        public string Email { get; init; } = string.Empty;
    }

    public sealed class DocumentUpdateRequest : IDocumentRequest
    {
        [EnumDataType(typeof(DocumentTypeEnum))]
        public DocumentTypeEnum DocumentType { get; init; }

        [Required]
        [StringLength(18)]
        [BrazilianDocument]
        public string DocumentNumber { get; init; } = string.Empty;
    }
}
