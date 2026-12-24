using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.UnitTests.UserUnitTests;

public class UserTests
{
    [Fact]
    public void Constructor_WithValidData_NormalizesNameAndEmail()
    {
        var user = new User("  Ana Gestora ", " Ana@Oficina.COM ", "hash", UserRoleEnum.Manager);

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("Ana Gestora", user.Name);
        Assert.Equal("ana@oficina.com", user.Email);
        Assert.Equal(UserRoleEnum.Manager, user.Role);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Deactivate_MakesUserInactive()
    {
        var user = new User("Ana", "a@b.com", "hash", UserRoleEnum.Manager);

        user.Deactivate();

        Assert.False(user.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Constructor_WithEmptyName_Throws(string? name) =>
        Assert.Throws<InvalidUserNameException>(() => new User(name!, "a@b.com", "hash", UserRoleEnum.Manager));

    [Fact]
    public void Constructor_WithNameAboveLimit_Throws() =>
        Assert.Throws<InvalidUserNameException>(() =>
            new User(new string('a', User.NameMaxLength + 1), "a@b.com", "hash", UserRoleEnum.Manager));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("sem-arroba")]
    [InlineData("a@b")]
    public void Constructor_WithInvalidEmail_Throws(string? email) =>
        Assert.Throws<InvalidUserEmailException>(() => new User("Ana", email!, "hash", UserRoleEnum.Manager));

    [Fact]
    public void Constructor_WithEmptyPasswordHash_Throws() =>
        Assert.Throws<EmptyUserPasswordHashException>(() => new User("Ana", "a@b.com", " ", UserRoleEnum.Manager));

    [Fact]
    public void Constructor_WithUndefinedRole_Throws() =>
        Assert.Throws<InvalidUserRoleException>(() => new User("Ana", "a@b.com", "hash", (UserRoleEnum)99));
}
