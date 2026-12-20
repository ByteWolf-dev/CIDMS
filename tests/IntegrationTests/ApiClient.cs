using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Queries;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dms.IntegrationTests;

/// <summary>Small HTTP client that signs in and sends the antiforgery header, like the Angular app does.</summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private ApiClient(HttpClient http) => Http = http;

    public HttpClient Http { get; }

    public static Task<ApiClient> EmployeeAsync(DmsFactory factory) => LoginAsync(factory, DemoDataSeeder.EmployeeEmail);
    public static Task<ApiClient> ReviewerAsync(DmsFactory factory) => LoginAsync(factory, DemoDataSeeder.ReviewerEmail);
    public static Task<ApiClient> AdminAsync(DmsFactory factory) => LoginAsync(factory, DemoDataSeeder.AdminEmail);

    public static async Task<ApiClient> AnonymousAsync(DmsFactory factory)
    {
        var client = new ApiClient(factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), // the cookies are only sent over HTTPS
            AllowAutoRedirect = false
        }));
        await client.RefreshAntiforgeryTokenAsync();
        return client;
    }

    public async Task RefreshAntiforgeryTokenAsync()
    {
        var response = await Http.GetAsync("/api/auth/antiforgery");
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("XSRF-TOKEN="));
        var token = Uri.UnescapeDataString(cookie["XSRF-TOKEN=".Length..cookie.IndexOf(';')]);
        Http.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        Http.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }

    public async Task<T> GetAsync<T>(string url)
    {
        var response = await Http.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<T>(response);
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public async Task<Guid> GetCategoryIdAsync(string name = "Legal") =>
        (await GetAsync<PagedResult<CategoryDto>>("/api/categories?pageSize=100")).Items.Single(c => c.Name == name).Id;

    public async Task<HttpResponseMessage> UploadDocumentAsync(
        byte[] content, string? title = null, string fileName = "test.pdf", Guid? categoryId = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(title ?? UniqueName()), "title" },
            { new StringContent((categoryId ?? await GetCategoryIdAsync()).ToString()), "categoryId" },
            { PdfContent(content), "file", fileName }
        };
        return await Http.PostAsync("/api/documents", form);
    }

    public async Task<DocumentDetailsDto> CreateDocumentAsync(string? title = null, string fileName = "test.pdf")
    {
        var response = await UploadDocumentAsync(UniquePdf(), title, fileName);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync<DocumentDetailsDto>(response);
    }

    public Task<HttpResponseMessage> UploadVersionAsync(Guid documentId, byte[] content, string fileName = "test.pdf") =>
        Http.PostAsync($"/api/documents/{documentId}/versions", new MultipartFormDataContent
        {
            { new StringContent("Changed content"), "changeDescription" },
            { PdfContent(content), "file", fileName }
        });

    public async Task<VersionDetailsDto> GetLatestVersionAsync(Guid documentId) =>
        (await GetAsync<List<VersionDetailsDto>>($"/api/documents/{documentId}/versions"))[0];

    public Task<HttpResponseMessage> SubmitAsync(VersionDetailsDto version) => PostActionAsync(version, "submit");
    public Task<HttpResponseMessage> ApproveAsync(VersionDetailsDto version) => PostActionAsync(version, "approve");

    public Task<HttpResponseMessage> RejectAsync(VersionDetailsDto version, string reason = "Not complete") =>
        Http.PostAsJsonAsync($"/api/versions/{version.Id}/reject", new { reason, version.RowVersion });

    /// <summary>Creates a document and submits version 1.</summary>
    public async Task<VersionDetailsDto> CreatePendingVersionAsync()
    {
        var document = await CreateDocumentAsync();
        var response = await SubmitAsync(await GetLatestVersionAsync(document.Id));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAsync<VersionDetailsDto>(response);
    }

    public static string UniqueName() => $"Test {Guid.NewGuid():N}";
    public static byte[] UniquePdf() => SamplePdf.Create(Guid.NewGuid().ToString());

    private static async Task<ApiClient> LoginAsync(DmsFactory factory, string email)
    {
        var client = await AnonymousAsync(factory);
        var response = await client.Http.PostAsJsonAsync("/api/auth/login", new { email, DmsFactory.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await client.RefreshAntiforgeryTokenAsync(); // the token belongs to the signed-in user
        return client;
    }

    private Task<HttpResponseMessage> PostActionAsync(VersionDetailsDto version, string action) =>
        Http.PostAsJsonAsync($"/api/versions/{version.Id}/{action}", new { version.RowVersion });

    private static ByteArrayContent PdfContent(byte[] content)
    {
        var part = new ByteArrayContent(content);
        part.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return part;
    }
}
