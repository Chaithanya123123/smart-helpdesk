namespace Helpdesk.Application.Common;

/// <summary>Mapped to HTTP 404 by the API's global exception handler.</summary>
public sealed class NotFoundException(string resource, object key)
    : Exception($"{resource} '{key}' was not found.");

/// <summary>Mapped to HTTP 403.</summary>
public sealed class ForbiddenException(string message = "You do not have access to this resource.")
    : Exception(message);

/// <summary>Mapped to HTTP 409.</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>Mapped to HTTP 401.</summary>
public sealed class UnauthorizedException(string message = "Invalid email or password.")
    : Exception(message);
