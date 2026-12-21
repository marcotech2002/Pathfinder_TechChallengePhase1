using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyDocumentException : DomainException
{
    public EmptyDocumentException()
        : base("The document number cannot be empty or null.") { }
}

public sealed class InvalidDocumentTypeException : DomainException
{
    public InvalidDocumentTypeException(DocumentTypeEnum type)
        : base($"The document type '{type}' is not supported.") { }
}

public sealed class InvalidDocumentNumberException : DomainException
{
    public string AttemptedNumber { get; }
    public DocumentTypeEnum DocumentType { get; }

    public InvalidDocumentNumberException(string attemptedNumber, DocumentTypeEnum documentType)
        : base($"The number '{attemptedNumber}' is not a valid {documentType}.")
    {
        AttemptedNumber = attemptedNumber;
        DocumentType = documentType;
    }
}
