using Microsoft.AspNetCore.Identity;

namespace Dms.Core.Data;

public class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
}
