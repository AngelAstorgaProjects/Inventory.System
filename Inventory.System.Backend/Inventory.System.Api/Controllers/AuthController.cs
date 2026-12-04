using Inventory.System.Api.Contracts.Auth;
using Inventory.System.Api.Extensions;
using Inventory.System.Api.Options;
using Inventory.System.Application.Common.Errors;
using Inventory.System.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Inventory.System.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly RefreshCookieOptions _cookie;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        IOptions<RefreshCookieOptions> cookieOptions,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _cookie = cookieOptions.Value;
        _logger = logger;
    }

    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.Username, request.Password);
        if (!result.IsSuccess)
        {
            return result.Error!.ToProblem();
        }

        var login = result.Value!;

        Response.Cookies.Append(_cookie.Name, login.RefreshToken,
            new CookieOptions(_cookie.Cookie) { Expires = login.RefreshTokenExpiresAt });

        return Ok(new AuthResponse(login.AccessToken, login.UserId, login.Name, login.LastName, login.Role.ToString()));
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var hasCsrfHeader = Request.Headers.ContainsKey(_cookie.CsrfHeaderName);
        var originAllowed = _cookie.AllowedOrigins.Contains(Request.Headers.Origin.ToString(), StringComparer.OrdinalIgnoreCase);
        if (!hasCsrfHeader || !originAllowed)
        {
            _logger.LogWarning("Refresh rejected by CSRF check");
            return Problem(statusCode: StatusCodes.Status403Forbidden, title: "Solicitud no permitida.");
        }

        var refreshToken = Request.Cookies[_cookie.Name];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return AuthErrors.InvalidRefreshToken.ToProblem();
        }

        var result = await _authService.RefreshTokenAsync(refreshToken);
        if (!result.IsSuccess)
        {
            // The cookie stays: another tab may have just rotated it.
            return result.Error!.ToProblem();
        }

        var refresh = result.Value!;
        Response.Cookies.Append(_cookie.Name, refresh.RefreshToken,
            new CookieOptions(_cookie.Cookie) { Expires = refresh.RefreshTokenExpiresAt });

        return Ok(new AuthResponse(refresh.AccessToken, refresh.UserId, refresh.Name, refresh.LastName, refresh.Role.ToString()));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var refreshToken = Request.Cookies[_cookie.Name];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await _authService.LogoutAsync(refreshToken);
        }

        Response.Cookies.Delete(_cookie.Name, _cookie.Cookie);
        return NoContent();
    }
}
