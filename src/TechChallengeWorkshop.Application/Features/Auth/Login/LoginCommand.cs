using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.Auth.Login;

public sealed record LoginCommand(
    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [MaxLength(User.EmailMaxLength, ErrorMessage = "O e-mail deve ter no máximo {1} caracteres.")]
    string Email,

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [MaxLength(User.PasswordMaxLength, ErrorMessage = "A senha deve ter no máximo {1} caracteres.")]
    string Password)
{
    public override string ToString() => $"{nameof(LoginCommand)} {{ Email = {Email} }}";
}
