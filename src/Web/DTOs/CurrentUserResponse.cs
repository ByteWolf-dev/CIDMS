namespace Dms.Web.DTOs;

public record CurrentUserResponse(Guid Id, string Email, string DisplayName, IList<string> Roles);
