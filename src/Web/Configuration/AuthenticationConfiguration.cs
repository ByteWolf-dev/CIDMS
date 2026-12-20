using Dms.Core.Data;
using Microsoft.AspNetCore.Identity;

namespace Dms.Web.Configuration;

public static class AuthenticationConfiguration
{
    public static void AddDmsAuthentication(this IServiceCollection services)
    {
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<DmsDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "DMS.Session";
            options.Cookie.HttpOnly = true; // JavaScript cannot read the session cookie
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);

            // An API answers with a status code instead of redirecting to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // Angular reads the XSRF-TOKEN cookie and sends its value back in this header.
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-XSRF-TOKEN";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }
}
