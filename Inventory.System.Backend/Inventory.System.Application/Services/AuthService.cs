using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.AuthModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class AuthService : IAuthService
{
    private readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);
    private const string DummyPasswordHash = "$2a$12$X5VlB671Rvq76Ipvn5L0/.NUrRVhiDevaPafbtqVhZ.l.2v8LqauO";   
    private readonly IUserRepository _userRepository;
    private readonly IUserSessionRepository _userSessionRepository;
    private readonly IHashService _hashService;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IUserSessionRepository userSessionRepository,
        IHashService hashService,
        ITokenService tokenService,
        TimeProvider timeProvider,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _userSessionRepository = userSessionRepository;
        _hashService = hashService;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<LoginResult>> LoginAsync(string username, string password)
    {
        var user = await _userRepository.GetUserByUsernameAsync(username);

        var isPasswordValid = _hashService.VerifyPassword(password, user?.PasswordHash ?? DummyPasswordHash);

        if (!isPasswordValid || user is null || !user.IsActive)
        {
            _logger.LogWarning("Login failed for username {Username}", username);
            return Result<LoginResult>.Failure(AuthErrors.InvalidCredentials);
        }

        var accessToken = _tokenService.GenerateToken(user.Id, user.Role);
        var refreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        var refreshTokenExpiresAt = _timeProvider.GetUtcNow() + SessionLifetime;

        await _userSessionRepository.CreateUserSessionAsync(user.Id, refreshTokenHash, refreshTokenExpiresAt);

        _logger.LogInformation("Login succeeded for user {UserId}", user.Id);
        return Result<LoginResult>.Success(new LoginResult(
            accessToken, refreshToken, refreshTokenExpiresAt, user.Id, user.Name, user.LastName, user.Role));
    }

    public async Task<Result<RefreshResult>> RefreshTokenAsync(string currentRefreshToken)
    {
        var currentHash = _tokenService.HashRefreshToken(currentRefreshToken);
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        var newHash = _tokenService.HashRefreshToken(newRefreshToken);

        var rotatedSession = await _userSessionRepository.RotateUserSessionAsync(currentHash, newHash);

        if (rotatedSession is null)
        {
            _logger.LogWarning("Refresh token rejected");
            return Result<RefreshResult>.Failure(AuthErrors.InvalidRefreshToken);
        }

        var accessToken = _tokenService.GenerateToken(rotatedSession.UserId, rotatedSession.Role);

        return Result<RefreshResult>.Success(new RefreshResult(accessToken, newRefreshToken, rotatedSession.ExpiresAt,
            rotatedSession.UserId, rotatedSession.Name, rotatedSession.LastName, rotatedSession.Role));
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
        await _userSessionRepository.RevokeUserSessionAsync(refreshTokenHash);
    }
}
