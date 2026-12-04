using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Inventory.System.Application.Common.Enums;
using Inventory.System.Application.Common.Models.UserModels;
using Inventory.System.Domain.Entities;
using Inventory.System.Domain.Enums;

namespace Inventory.System.Api.Contracts.Users;

public record GetUsersQuery(
    [Range(1, int.MaxValue)] int Page = 1,
    [Range(1, 100)] int PageSize = 10,
    [MaxLength(100)] string? Search = null,
    [EnumDataType(typeof(UserRole))] UserRole? Role = null,
    bool? IsActive = null,
    UserOrderBy? OrderBy = null,
    ListSortDirection? OrderDirection = null)
{
    public UserPaginationFilters ToFilters() => new()
    {
        Page = Page,
        PageSize = PageSize,
        Search = Search,
        Role = Role,
        IsActive = IsActive,
        OrderBy = OrderBy,
        OrderDirection = OrderDirection
    };
}

public record CreateUserRequest(
    [Required, MaxLength(User.UsernameMaxLength)] string Username,
    [Required, MaxLength(User.NameMaxLength)] string Name,
    [Required, MaxLength(User.LastNameMaxLength)] string LastName,
    [Required, MaxLength(User.EmailMaxLength), EmailAddress] string Email,
    [property: JsonRequired][EnumDataType(typeof(UserRole))] UserRole Role,
    [Required, MinLength(User.PasswordMinLength), MaxLength(User.PasswordMaxLength)] string Password)
{
    public SaveUserCommand ToCommand() => new(Username, Name, LastName, Email, Role, Password);
}

// Password is optional: null keeps the current one
public record UpdateUserRequest(
    [Required, MaxLength(User.UsernameMaxLength)] string Username,
    [Required, MaxLength(User.NameMaxLength)] string Name,
    [Required, MaxLength(User.LastNameMaxLength)] string LastName,
    [Required, MaxLength(User.EmailMaxLength), EmailAddress] string Email,
    [property: JsonRequired][EnumDataType(typeof(UserRole))] UserRole Role,
    [MinLength(User.PasswordMinLength), MaxLength(User.PasswordMaxLength)] string? Password = null)
{
    public SaveUserCommand ToCommand() => new(Username, Name, LastName, Email, Role, Password);
}

public record SetUserStatusRequest([property: JsonRequired] bool IsActive);

public record CreatedUserResponse(int Id);
