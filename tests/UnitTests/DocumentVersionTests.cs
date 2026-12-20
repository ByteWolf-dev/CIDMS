using Dms.Domain.Entities;
using Dms.Domain.Enums;
using Dms.Domain.Exceptions;

namespace Dms.UnitTests;

public class DocumentVersionTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ReviewerId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NewVersion_StartsAsDraft()
    {
        Assert.Equal(VersionStatus.Draft, CreateDraft().Status);
    }

    [Fact]
    public void SubmitForReview_Draft_BecomesPending()
    {
        var version = CreateDraft();

        version.SubmitForReview();

        Assert.Equal(VersionStatus.PendingReview, version.Status);
    }

    [Fact]
    public void Approve_PendingVersion_StoresReviewer()
    {
        var version = CreatePending();

        version.Approve(ReviewerId, Now);

        Assert.Equal(VersionStatus.Approved, version.Status);
        Assert.Equal(ReviewerId, version.ReviewedById);
        Assert.Equal(Now, version.ReviewedAtUtc);
    }

    [Fact]
    public void Reject_PendingVersion_StoresReason()
    {
        var version = CreatePending();

        version.Reject(ReviewerId, " Page 2 is missing. ", Now);

        Assert.Equal(VersionStatus.Rejected, version.Status);
        Assert.Equal("Page 2 is missing.", version.RejectionReason);
    }

    [Fact]
    public void Reject_WithoutReason_IsRefused()
    {
        var version = CreatePending();

        Assert.Throws<InvalidInputException>(() => version.Reject(ReviewerId, " ", Now));
        Assert.Equal(VersionStatus.PendingReview, version.Status);
    }

    [Fact]
    public void Approve_Draft_IsRefused()
    {
        var version = CreateDraft();

        Assert.Throws<ConflictException>(() => version.Approve(ReviewerId, Now));
        Assert.Equal(VersionStatus.Draft, version.Status);
    }

    [Fact]
    public void ApprovedVersion_AllowsNoFurtherTransition()
    {
        var version = CreatePending();
        version.Approve(ReviewerId, Now);

        Assert.Throws<ConflictException>(() => version.SubmitForReview());
        Assert.Throws<ConflictException>(() => version.Approve(ReviewerId, Now));
        Assert.Throws<ConflictException>(() => version.Reject(ReviewerId, "Too late", Now));
    }

    [Fact]
    public void Review_OwnUpload_IsForbidden()
    {
        var version = CreatePending();

        Assert.Throws<ForbiddenException>(() => version.Approve(OwnerId, Now));
        Assert.Throws<ForbiddenException>(() => version.Reject(OwnerId, "Reason", Now));
        Assert.Equal(VersionStatus.PendingReview, version.Status);
    }

    private static DocumentVersion CreateDraft() =>
        new(Guid.NewGuid(), 1, "file.pdf", [1, 2, 3], "HASH", null, OwnerId, Now);

    private static DocumentVersion CreatePending()
    {
        var version = CreateDraft();
        version.SubmitForReview();
        return version;
    }
}
