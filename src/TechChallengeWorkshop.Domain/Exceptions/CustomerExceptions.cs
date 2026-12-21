using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class EmptyCustomerNameException : DomainException
{
    public EmptyCustomerNameException()
        : base("The customer name cannot be empty or null.") { }
}

public sealed class NullCustomerDocumentException : DomainException
{
    public NullCustomerDocumentException()
        : base("The client document cannot be null.") { }
}

public sealed class EmptyCustomerPhoneException : DomainException
{
    public EmptyCustomerPhoneException()
        : base("The customer's phone number cannot be empty or null.") { }
}

public sealed class InvalidCustomerPhoneException : DomainException
{
    public InvalidCustomerPhoneException()
        : base("The customer's phone number is invalid.") { }
}

public sealed class EmptyCustomerEmailException : DomainException
{
    public EmptyCustomerEmailException()
        : base("The customer's email cannot be empty or null.") { }
}

public sealed class InvalidCustomerEmailException : DomainException
{
    public InvalidCustomerEmailException()
        : base("The customer's email is invalid.") { }
}
