namespace Dms.Core.Models;

/// <summary>The signed-in user, always taken from the server-side identity and never from request data.</summary>
public record CurrentUser(Guid Id, bool IsReviewer, bool IsAdmin);
