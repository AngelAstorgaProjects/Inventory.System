namespace Inventory.System.Application.Common.Results;

// One value per HTTP mapping in section 13 of the project documentation.
public enum ErrorType { Validation, Unauthorized, Forbidden, NotFound, Conflict }
    
public record Error(string Code, string Message, ErrorType Type);
