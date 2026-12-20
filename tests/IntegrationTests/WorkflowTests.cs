using System.Net;
using Dms.Core.Models;
using Dms.Domain.Enums;

namespace Dms.IntegrationTests;

[Collection(DmsCollection.Name)]
public class WorkflowTests(DmsFactory factory)
{
    [Fact]
    public async Task RejectedThenCorrectedDocument_KeepsCompleteHistory()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var reviewer = await ApiClient.ReviewerAsync(factory);
        var first = await employee.CreatePendingVersionAsync();

        Assert.Equal(HttpStatusCode.OK, (await reviewer.RejectAsync(first, "Page missing")).StatusCode);
        await employee.UploadVersionAsync(first.DocumentId, ApiClient.UniquePdf());
        await employee.SubmitAsync(await employee.GetLatestVersionAsync(first.DocumentId));
        var second = await reviewer.GetLatestVersionAsync(first.DocumentId);
        Assert.Equal(HttpStatusCode.OK, (await reviewer.ApproveAsync(second)).StatusCode);

        var versions = await employee.GetAsync<List<VersionDetails>>($"/api/documents/{first.DocumentId}/versions");
        Assert.Equal([VersionStatus.Approved, VersionStatus.Rejected], versions.Select(version => version.Status));
        Assert.Equal("Page missing", versions[1].RejectionReason);
        Assert.Equal("Robin Reviewer", versions[1].ReviewedByName);

        var audit = await employee.GetAsync<List<AuditEntry>>($"/api/documents/{first.DocumentId}/audit");
        Assert.Equal(
            [
                AuditAction.Approved, AuditAction.SubmittedForReview, AuditAction.VersionUploaded,
                AuditAction.Rejected, AuditAction.SubmittedForReview, AuditAction.DocumentUploaded
            ],
            audit.Select(entry => entry.Action));
    }

    [Fact]
    public async Task Approve_Draft_Returns409WithoutAuditEntry()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var admin = await ApiClient.AdminAsync(factory);
        var document = await employee.CreateDocumentAsync();
        var draft = await employee.GetLatestVersionAsync(document.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await admin.ApproveAsync(draft)).StatusCode);

        Assert.Single(await employee.GetAsync<List<AuditEntry>>($"/api/documents/{document.Id}/audit"));
    }

    [Fact]
    public async Task Approve_OwnUpload_IsForbiddenForReviewerAndAdmin()
    {
        foreach (var client in new[] { await ApiClient.ReviewerAsync(factory), await ApiClient.AdminAsync(factory) })
        {
            var pending = await client.CreatePendingVersionAsync();

            Assert.Equal(HttpStatusCode.Forbidden, (await client.ApproveAsync(pending)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.RejectAsync(pending)).StatusCode);
        }
    }

    [Fact]
    public async Task Employee_CannotReviewOrOpenTheQueue()
    {
        var admin = await ApiClient.AdminAsync(factory);
        var employee = await ApiClient.EmployeeAsync(factory);
        var pending = await admin.CreatePendingVersionAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await employee.ApproveAsync(pending)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.Http.GetAsync("/api/versions/pending")).StatusCode);
    }

    [Fact]
    public async Task Submit_ByOtherUser_IsForbidden()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var admin = await ApiClient.AdminAsync(factory);
        var document = await employee.CreateDocumentAsync();
        var draft = await employee.GetLatestVersionAsync(document.Id);

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.SubmitAsync(draft)).StatusCode);
    }

    [Fact]
    public async Task Reject_WithoutReason_Returns400()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var reviewer = await ApiClient.ReviewerAsync(factory);
        var pending = await employee.CreatePendingVersionAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await reviewer.RejectAsync(pending, "")).StatusCode);
    }

    [Fact]
    public async Task ReviewQueue_ContainsPendingVersion()
    {
        var employee = await ApiClient.EmployeeAsync(factory);
        var reviewer = await ApiClient.ReviewerAsync(factory);
        var pending = await employee.CreatePendingVersionAsync();

        var queue = await reviewer.GetAsync<PagedResult<VersionDetails>>("/api/versions/pending?pageSize=100");

        Assert.Contains(queue.Items, version => version.Id == pending.Id);
    }
}
