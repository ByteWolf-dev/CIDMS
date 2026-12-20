namespace Dms.Domain.Exceptions;

/// <summary>The user is known but may not perform this action (HTTP 403).</summary>
public class ForbiddenException(string message) : Exception(message);
