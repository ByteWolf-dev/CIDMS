using Dms.Core.Models;
using Dms.Core.Services;
using Dms.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dms.Core.Data;

/// <summary>Development-only demo data. Safe to run on every start: existing records are not duplicated.</summary>
public class DemoDataSeeder(
    DmsDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    DocumentService documents,
    WorkflowService workflow)
{
    public const string EmployeeEmail = "employee@dms.local";
    public const string ReviewerEmail = "reviewer@dms.local";
    public const string AdminEmail = "admin@dms.local";

    private static readonly string[] CategoryNames =
        ["Human Resources", "Accounting", "Legal", "IT Policies", "Quality Management"];

    public async Task SeedAccountsAndCategoriesAsync(string password)
    {
        await SeedAccountAsync(EmployeeEmail, "Erin Employee", RoleNames.Employee, password);
        await SeedAccountAsync(ReviewerEmail, "Robin Reviewer", RoleNames.Reviewer, password);
        await SeedAccountAsync(AdminEmail, "Alex Admin", RoleNames.Admin, password);

        foreach (var name in CategoryNames)
        {
            var normalizedName = name.ToUpperInvariant();
            if (!await db.Categories.AnyAsync(category => category.NormalizedName == normalizedName))
            {
                db.Categories.Add(new Category { Name = name, Description = $"Documents for {name}" });
            }
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Uses the real services, so statuses, hashes and audit entries are consistent.</summary>
    public async Task SeedDocumentsAsync()
    {
        if (await db.Documents.AnyAsync())
        {
            return;
        }

        var employee = await GetUserAsync(EmployeeEmail, isReviewer: false);
        var reviewer = await GetUserAsync(ReviewerEmail, isReviewer: true);

        // Approved version 1 plus a newer draft: the draft does not hide the approved version.
        var handbook = await CreateAsync("Employee Handbook", "Human Resources", employee);
        await ReviewLatestAsync(handbook, employee, reviewer, rejectionReason: null);
        await AddVersionAsync(handbook, "Employee Handbook", "Remote work section added", employee);

        // Waiting in the review queue.
        var expenses = await CreateAsync("Travel Expense Policy", "Accounting", employee);
        await SubmitLatestAsync(expenses, employee);

        // Rejected, then corrected and approved.
        var backup = await CreateAsync("Backup Guideline", "IT Policies", employee);
        await ReviewLatestAsync(backup, employee, reviewer, rejectionReason: "The retention period is missing.");
        await AddVersionAsync(backup, "Backup Guideline", "Retention period added", employee);
        await ReviewLatestAsync(backup, employee, reviewer, rejectionReason: null);

        await CreateAsync("Supplier Contract Template", "Legal", employee);

        // Uploaded by the reviewer: only someone else (the admin) can approve it.
        var checklist = await CreateAsync("Audit Checklist", "Quality Management", reviewer);
        await SubmitLatestAsync(checklist, reviewer);
    }

    private async Task SeedAccountAsync(string email, string displayName, string role, string password)
    {
        if (!await roles.RoleExistsAsync(role))
        {
            EnsureSucceeded(await roles.CreateAsync(new IdentityRole<Guid>(role)));
        }

        if (await users.FindByEmailAsync(email) is null)
        {
            var user = new ApplicationUser { UserName = email, Email = email, DisplayName = displayName };
            EnsureSucceeded(await users.CreateAsync(user, password));
            EnsureSucceeded(await users.AddToRoleAsync(user, role));
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }

    private async Task<CurrentUser> GetUserAsync(string email, bool isReviewer)
    {
        var user = await users.FindByEmailAsync(email);
        return new CurrentUser(user!.Id, isReviewer, IsAdmin: false);
    }

    private async Task<Guid> CreateAsync(string title, string categoryName, CurrentUser owner)
    {
        var category = await db.Categories.SingleAsync(c => c.Name == categoryName);
        return await documents.CreateAsync(
            new CreateDocument(title, category.Id, "Initial version", CreateFile(title, 1)), owner, default);
    }

    private Task AddVersionAsync(Guid documentId, string title, string change, CurrentUser owner) =>
        documents.AddVersionAsync(documentId, CreateFile(title, 2), change, owner, default);

    private async Task<VersionDetails> SubmitLatestAsync(Guid documentId, CurrentUser owner)
    {
        var latest = (await documents.GetVersionsAsync(documentId, owner, default))[0];
        return await workflow.SubmitAsync(latest.Id, latest.RowVersion, owner, default);
    }

    private async Task ReviewLatestAsync(
        Guid documentId,
        CurrentUser owner,
        CurrentUser reviewer,
        string? rejectionReason)
    {
        var pending = await SubmitLatestAsync(documentId, owner);
        if (rejectionReason is null)
        {
            await workflow.ApproveAsync(pending.Id, pending.RowVersion, reviewer, default);
        }
        else
        {
            await workflow.RejectAsync(pending.Id, rejectionReason, pending.RowVersion, reviewer, default);
        }
    }

    private static UploadedFile CreateFile(string title, int versionNumber) =>
        new($"{title.Replace(' ', '-')}-v{versionNumber}.pdf",
            SamplePdf.Create(title, $"Version {versionNumber}", "Synthetic demo content"));
}
