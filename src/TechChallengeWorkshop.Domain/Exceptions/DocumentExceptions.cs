using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyDocumentException : DomainException
{
    public EmptyDocumentException()
        : base("O número do documento não pode estar vazio nem ser nulo.") { }
}

public sealed class InvalidDocumentTypeException : DomainException
{
    public InvalidDocumentTypeException(DocumentTypeEnum type)
        : base($"O tipo de documento '{type}' não é suportado.") { }
}

public sealed class InvalidDocumentNumberException : DomainException
{
    public string AttemptedNumber { get; }
    public DocumentTypeEnum DocumentType { get; }

    public InvalidDocumentNumberException(string attemptedNumber, DocumentTypeEnum documentType)
        : base($"O número '{attemptedNumber}' não é um(a) {documentType} válido(a).")
    {
        AttemptedNumber = attemptedNumber;
        DocumentType = documentType;
    }
}
