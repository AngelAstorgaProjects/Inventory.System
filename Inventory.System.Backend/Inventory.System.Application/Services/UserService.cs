using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Common.Models.PaginationModels;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Application.Common.Results;
using Inventory.System.Application.Interfaces.Authentication;
using Inventory.System.Application.Interfaces.Persistence;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Inventory.System.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IHashService _hashService;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository userRepository,
        IHashService hashService,
        ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _hashService = hashService;
        _logger = logger;
    }

    public async Task<Result<UserDetail>> GetUserByIdAsync(int id)
    {
        var user = await _userRepository.GetUserByIdAsync(id);

        if (user is null)
        {
            _logger.LogWarning("User {UserId} not found", id);
            return Result<UserDetail>.Failure(UserErrors.UserNotFound);
        }

        return Result<UserDetail>.Success(user);
    }

    public Task<PaginationResult<UserListItem>> GetPaginatedUsersAsync(UserPaginationFilters filters, CancellationToken ct) =>
        _userRepository.GetPaginatedUsersAsync(filters, ct);

    public async Task<Result<int>> CreateUserAsync(SaveUserCommand command)
    {
        ArgumentNullException.ThrowIfNull(command.Password);

        var user = new User(command.Username, command.Name, command.LastName, command.Email, command.Role,
            _hashService.HashPassword(command.Password));

        var (result, userId) = await _userRepository.CreateUserAsync(user);

        if (result != SaveUserResult.Saved)
        {
            _logger.LogWarning("User not created: {Result}", result);
            return Result<int>.Failure(ConflictError(result));
        }

        _logger.LogInformation("User {UserId} created", userId);
        return Result<int>.Success(userId);
    }

    public async Task<Result> UpdateUserAsync(int id, SaveUserCommand command, int currentUserId)
    {
        if (id == currentUserId && command.Role != UserRole.Administrator)
        {
            _logger.LogWarning("User {UserId} tried to remove their own administrator role", id);
            return Result.Failure(UserErrors.CannotRemoveOwnAdminRole);
        }

        var passwordHash = command.Password is null ? null : _hashService.HashPassword(command.Password);
        var user = new User(id, command.Username, command.Name, command.LastName, command.Email, command.Role, passwordHash);

        var result = await _userRepository.UpdateUserAsync(user);

        switch (result)
        {
            case SaveUserResult.Saved:
                _logger.LogInformation("User {UserId} updated", id);
                return Result.Success();
            case SaveUserResult.NotFound:
                _logger.LogWarning("User {UserId} not found for update", id);
                return Result.Failure(UserErrors.UserNotFound);
            default:
                _logger.LogWarning("User {UserId} not updated: {Result}", id, result);
                return Result.Failure(ConflictError(result));
        }
    }

    public async Task<Result> SetUserIsActiveAsync(int id, bool isActive, int currentUserId)
    {
        if (id == currentUserId && !isActive)
        {
            _logger.LogWarning("User {UserId} tried to deactivate themselves", id);
            return Result.Failure(UserErrors.CannotDeactivateSelf);
        }

        var found = await _userRepository.SetUserIsActiveAsync(id, isActive);

        if (!found)
        {
            _logger.LogWarning("User {UserId} not found for status change", id);
            return Result.Failure(UserErrors.UserNotFound);
        }

        _logger.LogInformation("User {UserId} status set to {IsActive}", id, isActive);
        return Result.Success();
    }

    private static Error ConflictError(SaveUserResult result) => result switch
    {
        SaveUserResult.UsernameConflict => UserErrors.UsernameAlreadyExists,
        SaveUserResult.EmailConflict => UserErrors.EmailAlreadyExists,
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Not a conflict result.")
    };
}
