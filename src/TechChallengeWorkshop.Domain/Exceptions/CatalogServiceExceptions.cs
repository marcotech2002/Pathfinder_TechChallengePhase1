using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyCatalogServiceNameException : DomainException
{
    public EmptyCatalogServiceNameException()
        : base("O nome do serviço não pode ser vazio ou nulo.") { }
}

public sealed class CatalogServiceNameTooLongException : DomainException
{
    public CatalogServiceNameTooLongException(int maxLength)
        : base($"O nome do serviço deve ter no máximo {maxLength} caracteres.") { }
}

public sealed class CatalogServiceDescriptionTooLongException : DomainException
{
    public CatalogServiceDescriptionTooLongException(int maxLength)
        : base($"A descrição do serviço deve ter no máximo {maxLength} caracteres.") { }
}

public sealed class InvalidCatalogServicePriceException : DomainException
{
    public InvalidCatalogServicePriceException()
        : base("O preço do serviço deve ser maior que zero.") { }
}

public sealed class InvalidCatalogServiceEstimatedTimeException : DomainException
{
    public InvalidCatalogServiceEstimatedTimeException()
        : base("O tempo estimado do serviço deve ser maior que zero.") { }
}
