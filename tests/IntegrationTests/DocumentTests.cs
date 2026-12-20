using System.Net;
using System.Net.Http.Json;
using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Queries;
using Dms.Core.Services;
using Dms.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Dms.IntegrationTests;

[Collection(DmsCollection.Name)]
public class DocumentTests(DmsFactory factory)
{
    [Fact]
    public async Task Upload_ValidPdf_CreatesDraftWithHashAndAuditEntry()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var pdf = ApiClient.UniquePdf();

        var response = await employee.UploadDocumentAsync(pdf, fileName: @"C:\private\report.pdf");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var document = await ApiClient.ReadAsync<DocumentDetailsDto>(response);
        var version = await employee.GetLatestVersionAsync(document.Id);
        Assert.Equal(1, version.VersionNumber);
        Assert.Equal(VersionStatus.Draft, version.Status);
        Assert.Equal("report.pdf", version.FileName);
        Assert.Equal(FileHasher.ComputeSha256(pdf), version.FileHash);

        var entry = Assert.Single(await employee.GetAsync<List<AuditEntryDto>>($"/api/documents/{document.Id}/audit"));
        Assert.Equal(AuditAction.DocumentUploaded, entry.Action);
        Assert.Equal("Lena Hofer", entry.ActorName);
        Assert.Equal(pdf, await employee.Http.GetByteArrayAsync($"/api/versions/{version.Id}/download"));
    }

    [Fact]
    public async Task Upload_InvalidInput_Returns400AndStoresNothing()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var tooLarge = new byte[10 * 1024 * 1024 + 1];
        "%PDF-"u8.CopyTo(tooLarge);
        var countBefore = await factory.QueryAsync(db => db.DocumentVersions.CountAsync());

        HttpResponseMessage[] responses =
        [
            await employee.UploadDocumentAsync("not a pdf"u8.ToArray()),
            await employee.UploadDocumentAsync(tooLarge),
            await employee.UploadDocumentAsync(ApiClient.UniquePdf(), title: " "),
            await employee.UploadDocumentAsync(ApiClient.UniquePdf(), categoryId: Guid.NewGuid())
        ];

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode));
        Assert.Equal(countBefore, await factory.QueryAsync(db => db.DocumentVersions.CountAsync()));
    }

    [Fact]
    public async Task UploadVersion_SameBytesWithOtherName_Returns409()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var pdf = ApiClient.UniquePdf();
        var document = await ApiClient.ReadAsync<DocumentDetailsDto>(await employee.UploadDocumentAsync(pdf));

        var response = await employee.UploadVersionAsync(document.Id, pdf, "other-name.pdf");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("identical to version 1", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UploadVersion_ChangedFile_KeepsThePreviousVersion()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var document = await employee.CreateDocumentAsync();

        var response = await employee.UploadVersionAsync(document.Id, ApiClient.UniquePdf());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var versions = await employee.GetAsync<List<VersionDetailsDto>>($"/api/documents/{document.Id}/versions");
        Assert.Equal([2, 1], versions.Select(version => version.VersionNumber));
    }

    [Fact]
    public async Task Integrity_ReportsChangedFileContent()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var document = await employee.CreateDocumentAsync();
        var version = await employee.GetLatestVersionAsync(document.Id);
        var url = $"/api/versions/{version.Id}/integrity";
        Assert.True((await employee.GetAsync<IntegrityResultDto>(url)).IsMatch);

        await factory.QueryAsync(db => db.Database.ExecuteSqlAsync(
            $"UPDATE DocumentVersions SET FileContent = 0x00 WHERE Id = {version.Id}"));

        Assert.False((await employee.GetAsync<IntegrityResultDto>(url)).IsMatch);
    }

    [Fact]
    public async Task UpdateMetadata_WithStaleToken_Returns409AndKeepsFirstChange()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var original = await employee.CreateDocumentAsync();

        var first = await PutAsync(employee, original, "First change");
        var second = await PutAsync(employee, original, "Second change");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("First change", (await employee.GetAsync<DocumentDetailsDto>($"/api/documents/{original.Id}")).Title);
        var audit = await employee.GetAsync<List<AuditEntryDto>>($"/api/documents/{original.Id}/audit");
        Assert.Single(audit, entry => entry.Action == AuditAction.MetadataUpdated);
    }

    [Fact]
    public async Task UpdateOrAddVersion_ByOtherUser_IsForbidden()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var admin = await ApiClient.AdminAsync(factory);
        var document = await employee.CreateDocumentAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await PutAsync(admin, document, "Changed")).StatusCode);
        var upload = await admin.UploadVersionAsync(document.Id, ApiClient.UniquePdf());
        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
    }

    [Fact]
    public async Task Draft_IsHiddenFromOtherUsersEverywhere()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var title = ApiClient.UniqueName();
        var document = await admin.CreateDocumentAsync(title);
        var version = await admin.GetLatestVersionAsync(document.Id);

        foreach (var client in new[] { await ApiClient.EmployeeAsync(factory), await ApiClient.ReviewerAsync(factory) })
        {
            string[] urls =
            [
                $"/api/documents/{document.Id}",
                $"/api/documents/{document.Id}/versions",
                $"/api/documents/{document.Id}/audit",
                $"/api/versions/{version.Id}/download",
                $"/api/versions/{version.Id}/preview",
                $"/api/versions/{version.Id}/integrity"
            ];
            foreach (var url in urls)
            {
                Assert.Equal(HttpStatusCode.NotFound, (await client.Http.GetAsync(url)).StatusCode);
            }
            Assert.Equal(0, (await SearchAsync(client, title)).TotalCount);
        }
    }

    [Fact]
    public async Task Download_WithoutLogin_ReturnsNoFile()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var version = await employee.GetLatestVersionAsync((await employee.CreateDocumentAsync()).Id);
        var anonymous = await ApiClient.AnonymousAsync(factory);

        foreach (var action in new[] { "download", "preview" })
        {
            var response = await anonymous.Http.GetAsync($"/api/versions/{version.Id}/{action}");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.DoesNotContain("%PDF", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task NewDraft_DoesNotHideTheApprovedVersion_AndStaysHidden()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var reviewer = await ApiClient.ReviewerAsync(factory);
        var employee = await ApiClient.EmployeeAsync(factory);
        var pending = await admin.CreatePendingVersionAsync();
        Assert.Equal(HttpStatusCode.OK, (await reviewer.ApproveAsync(pending)).StatusCode);
        await admin.UploadVersionAsync(pending.DocumentId, ApiClient.UniquePdf(), "secret-draft.pdf");

        var document = await employee.GetAsync<DocumentDetailsDto>($"/api/documents/{pending.DocumentId}");
        var version = Assert.Single(
            await employee.GetAsync<List<VersionDetailsDto>>($"/api/documents/{pending.DocumentId}/versions"));
        var row = Assert.Single((await SearchAsync(employee, pending.DocumentTitle)).Items);

        Assert.Equal(pending.Id, document.PublishedVersionId);
        Assert.Equal(1, version.VersionNumber);
        Assert.Equal((1, VersionStatus.Approved), (row.LatestVersionNumber, row.LatestStatus));
        Assert.Equal(0, (await SearchAsync(employee, "secret-draft")).TotalCount);
        var audit = await employee.Http.GetAsync($"/api/documents/{pending.DocumentId}/audit");
        Assert.Equal(HttpStatusCode.Forbidden, audit.StatusCode);
    }

    [Fact]
    public async Task List_FiltersSortsAndPages_WithoutFileContent()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var prefix = ApiClient.UniqueName();
        foreach (var letter in new[] { "B", "C", "A" })
        {
            await employee.CreateDocumentAsync($"{prefix} {letter}");
        }
        var url = $"/api/documents?search={Uri.EscapeDataString(prefix)}&sortBy=title&sortDescending=false&pageSize=2";

        var first = await employee.GetAsync<PagedResult<DocumentListItemDto>>(url + "&status=Draft");
        var second = await employee.GetAsync<PagedResult<DocumentListItemDto>>(url + "&page=2");
        var approved = await employee.GetAsync<PagedResult<DocumentListItemDto>>(url + "&status=Approved");
        var otherCategory = await employee.GetCategoryIdAsync("Accounting");
        var filtered = await employee.GetAsync<PagedResult<DocumentListItemDto>>(url + $"&categoryId={otherCategory}");

        Assert.Equal(3, first.TotalCount);
        Assert.Equal([$"{prefix} A", $"{prefix} B"], first.Items.Select(item => item.Title));
        Assert.Equal([$"{prefix} C"], second.Items.Select(item => item.Title));
        Assert.Equal(0, approved.TotalCount);
        Assert.Equal(0, filtered.TotalCount);
        Assert.DoesNotContain("content", await employee.Http.GetStringAsync(url), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("title")]
    [InlineData("category")]
    [InlineData("status")]
    [InlineData("updated")]
    public async Task List_SupportsEverySortFieldInBothDirections(string field)
    {
        var employee = await ApiClient.EmployeeAsync(factory);

        await employee.GetAsync<PagedResult<DocumentListItemDto>>($"/api/documents?sortBy={field}&sortDescending=true");
        await employee.GetAsync<PagedResult<DocumentListItemDto>>($"/api/documents?sortBy={field}&sortDescending=false");
    }

    [Fact]
    public async Task List_InvalidPaging_Returns400()
    {
        var employee = await ApiClient.EmployeeAsync(factory);

        var response = await employee.Http.GetAsync("/api/documents?page=0&pageSize=5000");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StatusCounts_MatchTheVisibleList()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        await employee.CreateDocumentAsync();

        var counts = await employee.GetAsync<List<StatusCountDto>>("/api/documents/status-counts");
        var list = await employee.GetAsync<PagedResult<DocumentListItemDto>>("/api/documents");

        Assert.Equal(list.TotalCount, counts.Sum(count => count.Count));
    }

    [Fact]
    public async Task Upload_WhenAuditWriteFails_RollsEverythingBack()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var title = ApiClient.UniqueName();

        // Temporarily make SQL Server refuse every new audit row.
        await ExecuteAsync("ALTER TABLE AuditLogs WITH NOCHECK ADD CONSTRAINT CK_Test_RefuseAll CHECK (1 = 0)");
        HttpResponseMessage response;
        try
        {
            response = await employee.UploadDocumentAsync(ApiClient.UniquePdf(), title);
        }
        finally
        {
            await ExecuteAsync("ALTER TABLE AuditLogs DROP CONSTRAINT CK_Test_RefuseAll");
        }

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.False(await factory.QueryAsync(db => db.Documents.AnyAsync(document => document.Title == title)));
    }

    private Task<int> ExecuteAsync(string sql) => factory.QueryAsync(db => db.Database.ExecuteSqlRawAsync(sql));

    private static Task<HttpResponseMessage> PutAsync(ApiClient client, DocumentDetailsDto document, string title) =>
        client.Http.PutAsJsonAsync(
            $"/api/documents/{document.Id}", new { title, document.CategoryId, document.RowVersion });

    private static Task<PagedResult<DocumentListItemDto>> SearchAsync(ApiClient client, string text) =>
        client.GetAsync<PagedResult<DocumentListItemDto>>($"/api/documents?search={Uri.EscapeDataString(text)}");
}
