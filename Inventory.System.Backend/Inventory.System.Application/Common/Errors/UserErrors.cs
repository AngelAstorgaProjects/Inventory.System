using Inventory.System.Application.Common.Results;

namespace Inventory.System.Application.Common.Errors;

public static class UserErrors
{
    public static readonly Error UsernameAlreadyExists =
        new("user.username_already_exists", "El nombre de usuario ya existe.", ErrorType.Conflict);

    public static readonly Error EmailAlreadyExists =
        new("user.email_already_exists", "El correo ya está registrado.", ErrorType.Conflict);

    public static readonly Error UserNotFound =
        new("user.not_found", "El usuario no se encontró.", ErrorType.NotFound);

    public static readonly Error CannotDeactivateSelf =
        new("user.cannot_deactivate_self", "No puedes desactivar tu propio usuario.", ErrorType.Conflict);

    public static readonly Error CannotRemoveOwnAdminRole =
        new("user.cannot_remove_own_admin_role", "No puedes quitarte el rol de administrador.", ErrorType.Conflict);
}
