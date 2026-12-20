using System.Globalization;
using Dms.Core.Dtos;
using Dms.Core.Models;
using Dms.Core.Services;
using Dms.Domain.Entities;
using Dms.Domain.Enums;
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

    private static readonly (string Email, string DisplayName, string Role)[] Accounts =
    [
        (EmployeeEmail, "Lena Hofer", RoleNames.Employee),
        (ReviewerEmail, "Markus Steiner", RoleNames.Reviewer),
        (AdminEmail, "Claudia Wagner", RoleNames.Admin),
        ("sarah.gruber@dms.local", "Sarah Gruber", RoleNames.Employee),
        ("jonas.leitner@dms.local", "Jonas Leitner", RoleNames.Employee),
        ("nina.fuchs@dms.local", "Nina Fuchs", RoleNames.Employee),
        ("tobias.moser@dms.local", "Tobias Moser", RoleNames.Employee),
        ("david.pichler@dms.local", "David Pichler", RoleNames.Employee),
        ("julia.brandner@dms.local", "Julia Brandner", RoleNames.Reviewer),
        ("stefan.wimmer@dms.local", "Stefan Wimmer", RoleNames.Reviewer)
    ];

    private static readonly (string Name, string Description)[] Categories =
    [
        ("Human Resources", "Contracts, onboarding, working time and holidays"),
        ("Accounting", "Invoices, budgets, reports and travel expenses"),
        ("Legal", "Contracts, data protection and licenses"),
        ("IT Policies", "Security, backups and system maintenance"),
        ("Quality Management", "Audits, complaints, suppliers and measuring tools")
    ];

    public async Task SeedAccountsAndCategoriesAsync(string password)
    {
        foreach (var (email, displayName, role) in Accounts)
        {
            await SeedAccountAsync(email, displayName, role, password);
        }

        foreach (var (name, description) in Categories)
        {
            var normalizedName = name.ToUpperInvariant();
            if (!await db.Categories.AnyAsync(category => category.NormalizedName == normalizedName))
            {
                db.Categories.Add(new Category { Name = name, Description = description });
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

        foreach (var document in DemoDocuments.All)
        {
            await SeedDocumentAsync(document);
        }
    }

    private async Task SeedDocumentAsync(DemoDocument demo)
    {
        var owner = await GetUserAsync(demo.Owner);
        var reviewer = await GetUserAsync(demo.Reviewer);
        var category = await db.Categories.SingleAsync(c => c.Name == demo.Category);
        var documentId = Guid.Empty;

        for (var number = 1; number <= demo.Versions.Length; number++)
        {
            var demoVersion = demo.Versions[number - 1];
            var fileName = demo.FileName(number);
            var file = new UploadedFile(fileName, DemoDocuments.ReadFile(fileName));

            if (number == 1)
            {
                documentId = await documents.CreateAsync(
                    new CreateDocumentDto(demo.Title, category.Id, demoVersion.Change, file), owner, default);
            }
            else
            {
                await documents.AddVersionAsync(documentId, file, demoVersion.Change, owner, default);
            }

            var version = (await documents.GetVersionsAsync(documentId, owner, default))[0];
            await ReviewAsync(version, demoVersion, owner, reviewer);
            await SetDatesAsync(version, demoVersion.UploadedOn);
        }
    }

    private async Task ReviewAsync(
        VersionDetailsDto version,
        DemoVersion demo,
        CurrentUser owner,
        CurrentUser reviewer)
    {
        if (demo.Status == VersionStatus.Draft)
        {
            return;
        }

        var pending = await workflow.SubmitAsync(version.Id, version.RowVersion, owner, default);
        if (demo.Status == VersionStatus.Approved)
        {
            await workflow.ApproveAsync(pending.Id, pending.RowVersion, reviewer, default);
        }
        else if (demo.Status == VersionStatus.Rejected)
        {
            await workflow.RejectAsync(pending.Id, demo.RejectionReason!, pending.RowVersion, reviewer, default);
        }
    }

    /// <summary>The services always use the current time. Demo data should look like a year of work.</summary>
    private async Task SetDatesAsync(VersionDetailsDto version, string uploadedOn)
    {
        var day = DateOnly.ParseExact(uploadedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var uploaded = new DateTimeOffset(day.ToDateTime(new TimeOnly(8, 40)), TimeSpan.Zero);
        var submitted = uploaded.AddMinutes(25);
        DateTimeOffset? reviewed = uploaded.AddHours(25);

        if (version.VersionNumber == 1)
        {
            await db.Documents.Where(d => d.Id == version.DocumentId).ExecuteUpdateAsync(update => update
                .SetProperty(d => d.CreatedAtUtc, uploaded)
                .SetProperty(d => d.UpdatedAtUtc, uploaded));
        }

        var versions = db.DocumentVersions.Where(v => v.Id == version.Id);
        await versions.ExecuteUpdateAsync(update => update.SetProperty(v => v.UploadedAtUtc, uploaded));
        await versions.Where(v => v.ReviewedAtUtc != null)
            .ExecuteUpdateAsync(update => update.SetProperty(v => v.ReviewedAtUtc, reviewed));

        var entries = db.AuditLogs.Where(entry => entry.DocumentVersionId == version.Id);
        await entries.Where(e => e.Action == AuditAction.DocumentUploaded || e.Action == AuditAction.VersionUploaded)
            .ExecuteUpdateAsync(update => update.SetProperty(e => e.OccurredAtUtc, uploaded));
        await entries.Where(e => e.Action == AuditAction.SubmittedForReview)
            .ExecuteUpdateAsync(update => update.SetProperty(e => e.OccurredAtUtc, submitted));
        await entries.Where(e => e.Action == AuditAction.Approved || e.Action == AuditAction.Rejected)
            .ExecuteUpdateAsync(update => update.SetProperty(e => e.OccurredAtUtc, reviewed.Value));

        db.ChangeTracker.Clear(); // the updates above bypass the loaded entities, which are now outdated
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

    private async Task<CurrentUser> GetUserAsync(string name)
    {
        var user = await users.FindByEmailAsync($"{name}@dms.local");
        return new CurrentUser(user!.Id, await users.IsInRoleAsync(user, RoleNames.Reviewer), IsAdmin: false);
    }
}
