using Inventory.System.Api.Contracts.Users;
using Inventory.System.Api.Extensions;
using Inventory.System.Application.Interfaces.Services;
using Inventory.System.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    // NameClaimType is "sub", which holds the user id (Program.cs)
    private int CurrentUserId => int.Parse(User.Identity!.Name!);

    [HttpGet]
    public async Task<IActionResult> GetUsers([FromQuery] GetUsersQuery query, CancellationToken ct)
    {
        return Ok(await _userService.GetPaginatedUsersAsync(query.ToFilters(), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetUserById(int id)
    {
        var result = await _userService.GetUserByIdAsync(id);
        return result.IsSuccess ? Ok(result.Value) : result.Error!.ToProblem();
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        var result = await _userService.CreateUserAsync(request.ToCommand());
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        return CreatedAtAction(nameof(GetUserById), new { id = result.Value }, new CreatedUserResponse(result.Value));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        var result = await _userService.UpdateUserAsync(id, request.ToCommand(), CurrentUserId);
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetUserStatus(int id, [FromBody] SetUserStatusRequest request)
    {
        var result = await _userService.SetUserIsActiveAsync(id, request.IsActive, CurrentUserId);
        return result.IsSuccess ? NoContent() : result.Error!.ToProblem();
    }
}
