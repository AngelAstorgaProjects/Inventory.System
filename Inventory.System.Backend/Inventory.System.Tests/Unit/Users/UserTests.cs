using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Tests.Unit.Users;

public sealed class UserTests
{
    private static User NewUser() => new("ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, "hash");

    [Fact]
    public void Constructor_WithValidData_TrimsText()
    {
        var user = new User(" ana ", " Ana ", " López ", " ana@tienda.mx ", UserRole.Administrator, "hash");

        Assert.Equal(0, user.Id);
        Assert.Equal(("ana", "Ana", "López", "ana@tienda.mx"), (user.Username, user.Name, user.LastName, user.Email));
        Assert.Equal(UserRole.Administrator, user.Role);
        Assert.Equal("hash", user.PasswordHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ForNewUser_WithoutPasswordHash_Throws(string passwordHash)
    {
        Assert.Throws<ArgumentException>(() => new User("ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, passwordHash));
    }

    [Fact]
    public void Constructor_WithId_AllowsNullPasswordHashToKeepTheCurrentOne()
    {
        var user = new User(5, "ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, null);

        Assert.Equal(5, user.Id);
        Assert.Null(user.PasswordHash);
    }

    [Fact]
    public void SetPasswordHash_WhenBlank_Throws()
    {
        Assert.Throws<ArgumentException>(() => NewUser().SetPasswordHash(" "));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void SetUsername_WhenBlank_Throws(string username)
    {
        var user = NewUser();

        Assert.Throws<ArgumentException>(() => user.SetUsername(username));
        Assert.Equal("ana", user.Username);
    }

    [Fact]
    public void Setters_WhenTooLong_Throw()
    {
        var user = NewUser();

        Assert.Throws<ArgumentException>(() => user.SetUsername(new string('a', User.UsernameMaxLength + 1)));
        Assert.Throws<ArgumentException>(() => user.SetName(new string('a', User.NameMaxLength + 1)));
        Assert.Throws<ArgumentException>(() => user.SetLastName(new string('a', User.LastNameMaxLength + 1)));
        Assert.Throws<ArgumentException>(() => user.SetEmail(new string('a', User.EmailMaxLength - 4) + "@b.mx"));
    }

    [Theory]
    [InlineData("ana")]
    [InlineData("@tienda.mx")]
    [InlineData("ana@")]
    [InlineData("ana@@tienda.mx")]
    public void SetEmail_WithInvalidFormat_Throws(string email)
    {
        var user = NewUser();

        Assert.Throws<ArgumentException>(() => user.SetEmail(email));
        Assert.Equal("ana@tienda.mx", user.Email);
    }

    [Fact]
    public void SetRole_WithUndefinedValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewUser().SetRole((UserRole)9));
    }
}
