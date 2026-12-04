using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class AuthErrors
{
    // Same error for unknown user, wrong password and inactive user, so the cause is not revealed.
    public static readonly Error InvalidCredentials =
        new("auth.invalid_credentials", "Usuario o contraseña incorrectos.", ErrorType.Unauthorized);

    public static readonly Error InvalidRefreshToken =
        new("auth.invalid_refresh_token", "La sesión no es válida o expiró.", ErrorType.Unauthorized);
}
