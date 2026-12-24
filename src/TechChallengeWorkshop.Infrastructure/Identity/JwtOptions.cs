using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace TechChallengeWorkshop.Infrastructure.Identity;

public sealed class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";
    public const int MinimumKeyBytes = 32;

    public string Key { get; init; } = string.Empty;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int ExpirationMinutes { get; init; } = 60;

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Encoding.UTF8.GetByteCount(Key) < MinimumKeyBytes)
            yield return new ValidationResult(
                $"Configure '{SectionName}:Key' com pelo menos {MinimumKeyBytes} bytes.", [nameof(Key)]);
    }
}
