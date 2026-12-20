using System.Security.Claims;
using Dms.Core.Models;

namespace Dms.Web.Configuration;

public static class CurrentUserExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal principal) => new(
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!),
        principal.IsInRole(RoleNames.Reviewer),
        principal.IsInRole(RoleNames.Admin));
}
