namespace SiteSync.API.Common;

/// <summary>
/// Custom application exceptions for consistent error handling.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entity, object id)
        : base($"{entity} with ID '{id}' was not found.") { }
}

public class ForbiddenException : Exception
{
    public ForbiddenException(string message = "You do not have permission to perform this action.")
        : base(message) { }
}

public class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message) { }
}

public class BadRequestException : Exception
{
    public BadRequestException(string message)
        : base(message) { }
}

public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message = "Authentication is required.")
        : base(message) { }
}
