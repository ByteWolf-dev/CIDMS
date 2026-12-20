using System.Net;
using System.Net.Http.Json;
using Dms.Core.Data;
using Dms.Web.DTOs;

namespace Dms.IntegrationTests;

[Collection(DmsCollection.Name)]
public class AuthenticationTests(DmsFactory factory)
{
    [Fact]
    public async Task Login_ThenLogout_StartsAndEndsTheSession()
    {
        var client = await ApiClient.EmployeeAsync(factory);
        var me = await client.GetAsync<CurrentUserResponse>("/api/auth/me");
        Assert.Equal(["Employee"], me.Roles);

        var logout = await client.Http.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var client = await ApiClient.AnonymousAsync(factory);

        var response = await client.Http.PostAsJsonAsync(
            "/api/auth/login", new { email = DemoDataSeeder.AdminEmail, password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WriteRequest_WithoutAntiforgeryToken_IsRefused()
    {
        var admin = await ApiClient.AdminAsync(factory);
        admin.Http.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        var response = await admin.Http.PostAsJsonAsync("/api/categories", new { name = ApiClient.UniqueName() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/documents")]
    [InlineData("/api/categories")]
    [InlineData("/api/versions/pending")]
    public async Task ProtectedEndpoint_WithoutLogin_Returns401(string url)
    {
        var client = await ApiClient.AnonymousAsync(factory);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Http.GetAsync(url)).StatusCode);
    }
}
