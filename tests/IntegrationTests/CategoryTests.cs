using System.Net;
using System.Net.Http.Json;
using Dms.Core.Dtos;

namespace Dms.IntegrationTests;

[Collection(DmsCollection.Name)]
public class CategoryTests(DmsFactory factory)
{
    [Fact]
    public async Task Admin_CanCreateUpdateAndDeleteUnusedCategory()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var category = await CreateAsync(admin);

        var update = await PutAsync(admin, category, "Renamed " + category.Name);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        category = await ApiClient.ReadAsync<CategoryDto>(update);
        Assert.StartsWith("Renamed", category.Name);

        Assert.Equal(HttpStatusCode.NoContent, (await DeleteAsync(admin, category)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.Http.GetAsync($"/api/categories/{category.Id}")).StatusCode);
    }

    [Fact]
    public async Task NonAdmin_CannotChangeCategories()
    {
        var category = await CreateAsync(await ApiClient.AdminAsync(factory));

        foreach (var client in new[] { await ApiClient.EmployeeAsync(factory), await ApiClient.ReviewerAsync(factory) })
        {
            var create = await client.Http.PostAsJsonAsync("/api/categories", new { name = "X" });
            Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync(client, category, "X")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await DeleteAsync(client, category)).StatusCode);
        }
    }

    [Fact]
    public async Task Create_SameNameInOtherCase_Returns409()
    {
        var admin = await ApiClient.AdminAsync(factory);

        var response = await admin.Http.PostAsJsonAsync("/api/categories", new { name = " LEGAL " });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Create_EmptyName_ReturnsFieldError()
    {
        var admin = await ApiClient.AdminAsync(factory);

        var response = await admin.Http.PostAsJsonAsync("/api/categories", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"name\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UpdateAndDelete_WithStaleToken_Return409AndKeepFirstChange()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var original = await CreateAsync(admin);
        var first = await PutAsync(admin, original, "First " + original.Name);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await PutAsync(admin, original, "Second")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await DeleteAsync(admin, original)).StatusCode);

        var current = await admin.GetAsync<CategoryDto>($"/api/categories/{original.Id}");
        Assert.Equal("First " + original.Name, current.Name);
    }

    [Fact]
    public async Task Delete_CategoryUsedByDocument_Returns409()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var category = await CreateAsync(admin);
        var upload = await admin.UploadDocumentAsync(ApiClient.UniquePdf(), categoryId: category.Id);
        var document = await ApiClient.ReadAsync<DocumentDetailsDto>(upload);

        Assert.Equal(HttpStatusCode.Conflict, (await DeleteAsync(admin, category)).StatusCode);

        var reloaded = await admin.GetAsync<DocumentDetailsDto>($"/api/documents/{document.Id}");
        Assert.Equal(category.Id, reloaded.CategoryId);
    }

    private static async Task<CategoryDto> CreateAsync(ApiClient admin)
    {
        var response = await admin.Http.PostAsJsonAsync("/api/categories", new { name = ApiClient.UniqueName() });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ApiClient.ReadAsync<CategoryDto>(response);
    }

    private static Task<HttpResponseMessage> PutAsync(ApiClient client, CategoryDto category, string name) =>
        client.Http.PutAsJsonAsync($"/api/categories/{category.Id}", new { name, category.RowVersion });

    private static Task<HttpResponseMessage> DeleteAsync(ApiClient client, CategoryDto category)
    {
        var token = Uri.EscapeDataString(Convert.ToBase64String(category.RowVersion));
        return client.Http.DeleteAsync($"/api/categories/{category.Id}?rowVersion={token}");
    }
}
