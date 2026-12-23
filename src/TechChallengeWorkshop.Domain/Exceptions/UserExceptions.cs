using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions;

public sealed class InvalidUserNameException : DomainException
{
    public InvalidUserNameException()
        : base("O nome do usuário é obrigatório e deve respeitar o tamanho máximo.") { }
}

public sealed class InvalidUserEmailException : DomainException
{
    public InvalidUserEmailException()
        : base("O e-mail do usuário é inválido.") { }
}

public sealed class EmptyUserPasswordHashException : DomainException
{
    public EmptyUserPasswordHashException()
        : base("O hash da senha do usuário não pode ser vazio ou nulo.") { }
}

public sealed class InvalidUserRoleException : DomainException
{
    public InvalidUserRoleException()
        : base("O perfil do usuário é inválido.") { }
}
