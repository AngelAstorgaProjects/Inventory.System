using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Services;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Inventory.System.Infrastructure.Options;
using Inventory.System.Infrastructure.Services;
using Inventory.System.Tests.Unit.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Inventory.System.Tests.Unit.Auth;

// Fake repositories, real hashing and tokens: a faked hash service would hide an invalid dummy hash.
public sealed class AuthServiceTests
{
    private const string Password = "Prueba123!";

    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly HashService Hashes = new();
    private static readonly string PasswordHash = Hashes.HashPassword(Password);

    private readonly FakeUserSessionRepository _sessions = new();
    private readonly TokenService _tokens = new(
        Options.Create(new JwtOptions { Issuer = "tests", Audience = "tests", SigningKey = new string('k', 32) }),
        TimeProvider.System);

    [Fact]
    public async Task Login_WithValidCredentials_StoresTheTokenHashFor12Hours()
    {
        var result = await Service(User()).LoginAsync("ana", Password);

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value!.UserId);
        Assert.NotEmpty(result.Value.AccessToken);

        var session = Assert.Single(_sessions.Created);
        Assert.Equal((7, _tokens.HashRefreshToken(result.Value.RefreshToken), Now.AddHours(12)), session);
        Assert.Equal(Now.AddHours(12), result.Value.RefreshTokenExpiresAt);
    }

    [Theory]
    [InlineData("ana", "wrong-password", true)]
    [InlineData("nobody", Password, true)]
    [InlineData("ana", Password, false)]
    public async Task Login_Rejected_ReturnsTheSameError_AndCreatesNoSession(string username, string password, bool isActive)
    {
        var result = await Service(User(isActive)).LoginAsync(username, password);

        Assert.False(result.IsSuccess);
        Assert.Equal(AuthErrors.InvalidCredentials, result.Error);
        Assert.Empty(_sessions.Created);
    }

    [Fact]
    public async Task Refresh_WithAValidSession_ReturnsNewTokens_AndKeepsTheOriginalExpiry()
    {
        var expiresAt = Now.AddHours(3);
        _sessions.RotationResult = new RotatedSession(7, "Ana", "Lopez", UserRole.Clerk, expiresAt);

        var result = await Service().RefreshTokenAsync("current-token");

        Assert.True(result.IsSuccess);
        Assert.Equal(expiresAt, result.Value!.RefreshTokenExpiresAt);
        Assert.Equal((7, "Ana", "Lopez", UserRole.Clerk),
            (result.Value.UserId, result.Value.Name, result.Value.LastName, result.Value.Role));

        var rotation = Assert.Single(_sessions.Rotations);
        Assert.Equal(_tokens.HashRefreshToken("current-token"), rotation.CurrentHash);
        Assert.Equal(_tokens.HashRefreshToken(result.Value.RefreshToken), rotation.NewHash);
    }

    [Fact]
    public async Task Refresh_WhenTheRepositoryRejectsTheToken_ReturnsInvalidRefreshToken()
    {
        var result = await Service().RefreshTokenAsync("current-token");

        Assert.False(result.IsSuccess);
        Assert.Equal(AuthErrors.InvalidRefreshToken, result.Error);
    }

    [Fact]
    public async Task Logout_RevokesByHash_NotByToken()
    {
        await Service().LogoutAsync("current-token");

        Assert.Equal(_tokens.HashRefreshToken("current-token"), Assert.Single(_sessions.Revoked));
    }

    private static UserCredentials User(bool isActive = true) =>
        new(7, "ana", "Ana", "Lopez", PasswordHash, UserRole.Clerk, isActive);

    private AuthService Service(params UserCredentials[] users) => new(
        new FakeUserRepository(users), 
        _sessions, 
        Hashes, 
        _tokens, 
        new FixedTime(), 
        NullLogger<AuthService>.Instance
        );

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
