using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyCustomerNameException : DomainException
{
    public EmptyCustomerNameException()
        : base("O nome do cliente não pode estar vazio ou ser nulo.") { }
}

public sealed class NullCustomerDocumentException : DomainException
{
    public NullCustomerDocumentException()
        : base("O documento do cliente não pode ser nulo.") { }
}

public sealed class EmptyCustomerPhoneException : DomainException
{
    public EmptyCustomerPhoneException()
        : base("O número de telefone do cliente não pode estar vazio ou ser nulo.") { }
}

public sealed class InvalidCustomerPhoneException : DomainException
{
    public InvalidCustomerPhoneException()
        : base("O número de telefone do cliente é inválido.") { }
}

public sealed class EmptyCustomerEmailException : DomainException
{
    public EmptyCustomerEmailException()
        : base("O e-mail do cliente não pode estar vazio ou ser nulo.") { }
}

public sealed class InvalidCustomerEmailException : DomainException
{
    public InvalidCustomerEmailException()
        : base("O e-mail do cliente é inválido.") { }
}
