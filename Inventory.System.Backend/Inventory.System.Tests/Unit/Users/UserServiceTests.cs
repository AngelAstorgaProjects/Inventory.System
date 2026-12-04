using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace Inventory.System.Tests.Unit.Users;

// Each test describes a situation in the database through the fake and checks the service's answer.
public sealed class UserServiceTests
{
    private const int AdminId = 1;
    private const string Password = "Secreta123";
    private static readonly HashService Hashes = new();
    private static readonly SaveUserCommand Command = new(" ana ", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, Password);

    private readonly FakeUserRepository _users = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_users, Hashes, NullLogger<UserService>.Instance);
    }

    [Fact]
    public async Task Create_WithFreeData_ReturnsNewIdAndStoresOnlyTheHash()
    {
        var result = await _service.CreateUserAsync(Command);

        Assert.True(result.IsSuccess);
        Assert.Equal(FakeUserRepository.NewUserId, result.Value);
        var created = Assert.Single(_users.Created);
        Assert.Equal("ana", created.Username);
        Assert.NotEqual(Password, created.PasswordHash);
        Assert.True(Hashes.VerifyPassword(Password, created.PasswordHash!));
    }

    [Theory]
    [InlineData(SaveUserResult.UsernameConflict, "user.username_already_exists")]
    [InlineData(SaveUserResult.EmailConflict, "user.email_already_exists")]
    public async Task Create_WhenFieldInUse_ReturnsTheMatchingConflict(SaveUserResult conflict, string code)
    {
        _users.Conflict = conflict;

        var result = await _service.CreateUserAsync(Command);

        Assert.Equal(code, result.Error!.Code);
    }

    [Fact]
    public async Task Create_WithInvalidData_ThrowsBeforeCallingTheRepository()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.CreateUserAsync(Command with { Email = "no-es-correo" }));

        Assert.Empty(_users.Created);
    }

    [Fact]
    public async Task Update_WithoutPassword_SendsNullHashToKeepTheCurrentOne()
    {
        var result = await _service.UpdateUserAsync(3, Command with { Password = null }, AdminId);

        Assert.True(result.IsSuccess);
        var updated = Assert.Single(_users.Updated);
        Assert.Equal(3, updated.Id);
        Assert.Null(updated.PasswordHash);
    }

    [Fact]
    public async Task Update_WithPassword_SendsItsHash()
    {
        await _service.UpdateUserAsync(3, Command, AdminId);

        Assert.True(Hashes.VerifyPassword(Password, Assert.Single(_users.Updated).PasswordHash!));
    }

    [Fact]
    public async Task Update_WhenUserDoesNotExist_ReturnsNotFound()
    {
        _users.UserExists = false;

        var result = await _service.UpdateUserAsync(3, Command, AdminId);

        Assert.Equal(UserErrors.UserNotFound, result.Error);
    }

    [Theory]
    [InlineData(SaveUserResult.UsernameConflict, "user.username_already_exists")]
    [InlineData(SaveUserResult.EmailConflict, "user.email_already_exists")]
    public async Task Update_WhenFieldInUse_ReturnsTheMatchingConflict(SaveUserResult conflict, string code)
    {
        _users.Conflict = conflict;

        var result = await _service.UpdateUserAsync(3, Command, AdminId);

        Assert.Equal(code, result.Error!.Code);
    }

    [Fact]
    public async Task Update_OwnUserWithoutAdminRole_IsRejectedWithoutCallingTheRepository()
    {
        var result = await _service.UpdateUserAsync(AdminId, Command with { Role = UserRole.Clerk }, AdminId);

        Assert.Equal(UserErrors.CannotRemoveOwnAdminRole, result.Error);
        Assert.Empty(_users.Updated);
    }

    [Fact]
    public async Task Update_OwnUserKeepingAdminRole_Succeeds()
    {
        var result = await _service.UpdateUserAsync(AdminId, Command with { Role = UserRole.Administrator }, AdminId);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task GetById_WhenUserExists_ReturnsTheDetail()
    {
        var detail = new UserDetail(4, "ana", "Ana", "López", "ana@tienda.mx", UserRole.Clerk, true,
            DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
        _users.StoredUser = detail;

        var result = await _service.GetUserByIdAsync(4);

        Assert.Equal(detail, result.Value);
    }

    [Fact]
    public async Task GetById_WhenUserDoesNotExist_ReturnsNotFound()
    {
        var result = await _service.GetUserByIdAsync(99);

        Assert.Equal(UserErrors.UserNotFound, result.Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetIsActive_OnAnotherUser_Succeeds(bool isActive)
    {
        var result = await _service.SetUserIsActiveAsync(4, isActive, AdminId);

        Assert.True(result.IsSuccess);
        Assert.Equal((4, isActive), Assert.Single(_users.StatusChanges));
    }

    [Fact]
    public async Task SetIsActive_WhenUserDoesNotExist_ReturnsNotFound()
    {
        _users.UserExists = false;

        var result = await _service.SetUserIsActiveAsync(99, false, AdminId);

        Assert.Equal(UserErrors.UserNotFound, result.Error);
    }

    [Fact]
    public async Task SetIsActive_DeactivatingSelf_IsRejectedWithoutCallingTheRepository()
    {
        var result = await _service.SetUserIsActiveAsync(AdminId, false, AdminId);

        Assert.Equal(UserErrors.CannotDeactivateSelf, result.Error);
        Assert.Empty(_users.StatusChanges);
    }
}
