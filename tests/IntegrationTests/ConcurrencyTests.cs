using System.Net;
using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Domain.Entities;
using Dms.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dms.IntegrationTests;

/// <summary>These rules depend on SQL Server: rowversion, unique indexes and transactions.</summary>
[Collection(DmsCollection.Name)]
public class ConcurrencyTests(DmsFactory factory)
{
    [Fact]
    public async Task SimultaneousApproveAndReject_OnlyOneWins()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var reviewer = await ApiClient.ReviewerAsync(factory);
        var admin = await ApiClient.AdminAsync(factory);
        var pending = await employee.CreatePendingVersionAsync();

        var responses = await Task.WhenAll(reviewer.ApproveAsync(pending), admin.RejectAsync(pending));

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
        var audit = await employee.GetAsync<List<AuditEntryDto>>($"/api/documents/{pending.DocumentId}/audit");
        Assert.Single(audit, entry => entry.Action is AuditAction.Approved or AuditAction.Rejected);
    }

    [Fact]
    public async Task TwoContextsWithTheSamePendingVersion_SecondSaveFails()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var pending = await employee.CreatePendingVersionAsync();
        await using var firstScope = factory.Services.CreateAsyncScope();
        await using var secondScope = factory.Services.CreateAsyncScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<DmsDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<DmsDbContext>();
        var reviewerId = (await firstDb.Users.SingleAsync(user => user.Email == DemoDataSeeder.ReviewerEmail)).Id;

        // Both read the pending version before either of them saves.
        var first = await firstDb.DocumentVersions.SingleAsync(version => version.Id == pending.Id);
        var second = await secondDb.DocumentVersions.SingleAsync(version => version.Id == pending.Id);
        first.Approve(reviewerId, DateTimeOffset.UtcNow);
        second.Reject(reviewerId, "Too late", DateTimeOffset.UtcNow);

        await firstDb.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    [Fact]
    public async Task SimultaneousUploadsOfTheSameFile_StoreItOnce()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var document = await employee.CreateDocumentAsync();
        var pdf = ApiClient.UniquePdf();

        var responses = await Task.WhenAll(
            Enumerable.Range(1, 5).Select(i => employee.UploadVersionAsync(document.Id, pdf, $"copy-{i}.pdf")));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        await AssertVersionsMatchAuditAsync(employee, document.Id, expectedVersions: 2);
    }

    [Fact]
    public async Task SimultaneousUploadsOfDifferentFiles_NeverShareAVersionNumber()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var document = await employee.CreateDocumentAsync();

        var responses = await Task.WhenAll(
            Enumerable.Range(1, 5).Select(_ => employee.UploadVersionAsync(document.Id, ApiClient.UniquePdf())));

        Assert.All(responses, response =>
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var created = responses.Count(response => response.StatusCode == HttpStatusCode.Created);
        Assert.InRange(created, 1, 5);
        await AssertVersionsMatchAuditAsync(employee, document.Id, expectedVersions: created + 1);
    }

    [Theory]
    [InlineData(1, "NEW-HASH")] // same version number
    [InlineData(2, null)]       // same file hash
    public async Task UniqueIndexes_RefuseDuplicatesEvenWithoutServiceChecks(int versionNumber, string? hash)
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var document = await employee.CreateDocumentAsync();
        var existing = await employee.GetLatestVersionAsync(document.Id);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DmsDbContext>();

        db.DocumentVersions.Add(new DocumentVersion(document.Id, versionNumber, "copy.pdf", [1],
            hash ?? existing.FileHash, null, existing.UploadedById, DateTimeOffset.UtcNow));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(2601, Assert.IsType<SqlException>(exception.InnerException).Number);
    }

    private static async Task AssertVersionsMatchAuditAsync(ApiClient client, Guid documentId, int expectedVersions)
    {
        var versions = await client.GetAsync<List<VersionDetailsDto>>($"/api/documents/{documentId}/versions");
        var audit = await client.GetAsync<List<AuditEntryDto>>($"/api/documents/{documentId}/audit");

        Assert.Equal(Enumerable.Range(1, expectedVersions).Reverse(), versions.Select(version => version.VersionNumber));
        Assert.Equal(expectedVersions, audit.Count);
    }
}
