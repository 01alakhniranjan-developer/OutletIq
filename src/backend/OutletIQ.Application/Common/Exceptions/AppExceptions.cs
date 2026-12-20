namespace OutletIQ.Application.Common.Exceptions;

// Application exceptions. The API's global exception handler maps each type to an HTTP status,
// so services can simply throw and controllers stay free of error-handling code.

/// <summary>404 - the requested record does not exist (or is outside the caller's scope and we do not reveal it).</summary>
public sealed class NotFoundException(string entity, object key)
    : Exception($"{entity} '{key}' was not found.");

/// <summary>403 - signed in, but not allowed to touch this outlet or record.</summary>
public sealed class ForbiddenException(string message = "You do not have access to this resource.")
    : Exception(message);

/// <summary>409 - the request conflicts with the current state (duplicate code, day already closed, ...).</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>401 - wrong credentials.</summary>
public sealed class UnauthorizedException(string message = "Invalid user name or password.") : Exception(message);

/// <summary>400 - the request is well formed but cannot be processed (for example an unsafe AI query).</summary>
public sealed class BadRequestException(string message) : Exception(message);
