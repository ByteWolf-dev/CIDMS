using Microsoft.OpenApi;

namespace Dms.Web.Configuration;

public static class SwaggerConfiguration
{
    // Fetches a fresh antiforgery token before every write request, so "Try it out" works like the Angular app.
    // Swashbuckle does not support the async keyword here, therefore the promise is returned directly.
    private const string AntiforgeryInterceptor =
        "(request) => { if ((request.method || 'GET').toUpperCase() === 'GET') { return request; } " +
        "return fetch('/api/auth/antiforgery').then(() => { " +
        "const cookie = document.cookie.split('; ').find(item => item.startsWith('XSRF-TOKEN=')); " +
        "request.headers['X-XSRF-TOKEN'] = decodeURIComponent(cookie.substring('XSRF-TOKEN='.length)); " +
        "return request; }); }";

    public static void AddDmsSwagger(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Document Management System API",
                Version = "v1",
                Description = "Sign in with POST /api/auth/login first. The browser then sends the session cookie "
                    + "automatically. Copy the Base64 rowVersion from a read response into update, delete and "
                    + "workflow requests. Errors use ProblemDetails: 400 invalid input, 401 not signed in, "
                    + "403 not allowed, 404 missing or hidden, 409 conflict."
            });
            options.IncludeXmlComments(typeof(SwaggerConfiguration).Assembly);
        });
    }

    public static void UseDmsSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options => options.UseRequestInterceptor(AntiforgeryInterceptor));
    }
}
