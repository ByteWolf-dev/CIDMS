namespace Dms.Domain.Exceptions;

/// <summary>The record does not exist or must stay hidden from the caller (HTTP 404).</summary>
public class NotFoundException(string message) : Exception(message);
