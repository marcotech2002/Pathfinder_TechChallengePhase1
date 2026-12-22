using System.Text.RegularExpressions;
using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Domain.Entities;

public partial class User : Entity
{
    public const int NameMaxLength = 150;
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 12;
    public const int PasswordMaxLength = 128;

    public string Name { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public UserRoleEnum Role { get; private set; }
    public bool IsActive { get; private set; }

    private User()
    {
    }

    public User(string name, string email, string passwordHash, UserRoleEnum role)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > NameMaxLength)
            throw new InvalidUserNameException();
        if (string.IsNullOrWhiteSpace(email)) throw new InvalidUserEmailException();

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.Length > EmailMaxLength || !EmailFormatRegex().IsMatch(normalizedEmail))
            throw new InvalidUserEmailException();

        if (string.IsNullOrWhiteSpace(passwordHash)) throw new EmptyUserPasswordHashException();
        if (!Enum.IsDefined(role)) throw new InvalidUserRoleException();

        Name = name.Trim();
        Email = normalizedEmail;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;
    }

    public void Deactivate() => IsActive = false;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailFormatRegex();
}
