using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "peca_insumo" in the ERD. Balances and the minimum stock belong to "estoque", a separate aggregate
public sealed class PartConsumable : Entity
{
    public const int CodeMaxLength = 40;
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public PartConsumableTypeEnum Type { get; private set; }
    public Money Price { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private PartConsumable()
    {
    }

    public PartConsumable(string code, string name, string? description, PartConsumableTypeEnum type, Money price)
    {
        SetDetails(code, name, description, type, price);
        IsActive = true;
    }

    public void Update(string code, string name, string? description, PartConsumableTypeEnum type, Money price) =>
        SetDetails(code, name, description, type, price);

    // Items are never deleted, so the history that references them is preserved
    public void Deactivate() => IsActive = false;

    // New reservations and stock withdrawals must call this before using the item
    public void EnsureActive()
    {
        if (!IsActive)
            throw new InactivePartConsumableException();
    }

    public static string NormalizeCode(string? code) => code?.Trim().ToUpperInvariant() ?? string.Empty;

    private void SetDetails(string code, string name, string? description, PartConsumableTypeEnum type, Money price)
    {
        ArgumentNullException.ThrowIfNull(price);

        var normalizedCode = NormalizeCode(code);
        if (normalizedCode.Length == 0)
            throw new EmptyPartConsumableCodeException();
        if (normalizedCode.Length > CodeMaxLength)
            throw new PartConsumableCodeTooLongException(CodeMaxLength);

        var trimmedName = name?.Trim();
        if (string.IsNullOrEmpty(trimmedName))
            throw new EmptyPartConsumableNameException();
        if (trimmedName.Length > NameMaxLength)
            throw new PartConsumableNameTooLongException(NameMaxLength);

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription?.Length > DescriptionMaxLength)
            throw new PartConsumableDescriptionTooLongException(DescriptionMaxLength);

        if (!Enum.IsDefined(type))
            throw new InvalidPartConsumableTypeException();

        Code = normalizedCode;
        Name = trimmedName;
        Description = trimmedDescription;
        Type = type;
        Price = price;
    }
}
