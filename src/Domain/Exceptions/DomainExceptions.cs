namespace Dms.Domain.Exceptions;

/// <summary>The record does not exist or must stay hidden from the caller (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>The user is known but may not perform this action (HTTP 403).</summary>
public class ForbiddenException(string message) : Exception(message);

/// <summary>The action contradicts the current state of the data (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>One input field is invalid according to existing data, e.g. an unknown category (HTTP 400).</summary>
public class InvalidInputException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
