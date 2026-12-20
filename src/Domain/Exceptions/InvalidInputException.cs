namespace Dms.Domain.Exceptions;

/// <summary>One input field is invalid according to existing data, e.g. an unknown category (HTTP 400).</summary>
public class InvalidInputException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
