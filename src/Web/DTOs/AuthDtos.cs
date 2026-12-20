namespace Dms.Web.DTOs;

public record LoginRequest(string Email, string Password);

public record CurrentUserResponse(Guid Id, string Email, string DisplayName, IList<string> Roles);
