namespace Dms.Domain.Exceptions;

/// <summary>The action contradicts the current state of the data (HTTP 409).</summary>
public class ConflictException(string message) : Exception(message);
