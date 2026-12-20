using Dms.Domain.Enums;

namespace Dms.Core.Data;

/// <summary>One uploaded version and how its review ended.</summary>
public record DemoVersion(string UploadedOn, string Change, VersionStatus Status, string? RejectionReason = null);

/// <summary>Owner and reviewer are the part of the email address before the @.</summary>
public record DemoDocument(string Title, string Category, string Owner, string Reviewer, DemoVersion[] Versions)
{
    public string FileName(int versionNumber) => $"{Title.Replace(' ', '-')}-v{versionNumber}.pdf";
}

/// <summary>
/// Documents of the fictional company "Muster GmbH". The PDF files are in the folder DemoFiles.
/// The dates are fixed, because they are also printed in the PDF files.
/// </summary>
public static class DemoDocuments
{
    public static readonly DemoDocument[] All =
    [
        new("Employee Handbook", "Human Resources", "employee", "reviewer",
        [
            new("2026-01-13", "Initial version", VersionStatus.Approved),
            new("2026-08-25", "Remote work section added", VersionStatus.Approved),
            new("2026-12-16", "Parental leave section added", VersionStatus.Draft)
        ]),
        new("Remote Work Policy", "Human Resources", "sarah.gruber", "reviewer",
        [
            new("2026-05-19", "Initial version", VersionStatus.Rejected, "The core hours are missing."),
            new("2026-05-27", "Core hours added", VersionStatus.Approved)
        ]),
        new("Onboarding Checklist", "Human Resources", "sarah.gruber", "julia.brandner",
        [
            new("2026-07-14", "Initial version", VersionStatus.Approved)
        ]),
        new("Job Description Software Developer", "Human Resources", "sarah.gruber", "reviewer",
        [
            new("2026-12-09", "Initial version", VersionStatus.PendingReview)
        ]),
        new("Holiday Planning 2027", "Human Resources", "sarah.gruber", "reviewer",
        [
            new("2026-12-15", "Initial version", VersionStatus.PendingReview)
        ]),
        new("Travel Expense Policy", "Accounting", "employee", "julia.brandner",
        [
            new("2026-02-24", "Initial version", VersionStatus.Approved),
            new("2026-12-17", "Mileage rate updated", VersionStatus.PendingReview)
        ]),
        new("Invoice 2026-1147", "Accounting", "jonas.leitner", "stefan.wimmer",
        [
            new("2026-11-04", "Initial version", VersionStatus.Approved)
        ]),
        new("Invoice 2026-1183", "Accounting", "jonas.leitner", "reviewer",
        [
            new("2026-12-11", "Initial version", VersionStatus.PendingReview)
        ]),
        new("Quarterly Report Q3 2026", "Accounting", "jonas.leitner", "julia.brandner",
        [
            new("2026-10-13", "Initial version", VersionStatus.Approved)
        ]),
        new("Budget Plan 2027", "Accounting", "jonas.leitner", "reviewer",
        [
            new("2026-11-25", "Initial version", VersionStatus.Rejected, "The training costs are not included."),
            new("2026-12-16", "Training costs added", VersionStatus.PendingReview)
        ]),
        new("Supplier Contract Template", "Legal", "employee", "reviewer",
        [
            new("2026-12-14", "Initial version", VersionStatus.Draft)
        ]),
        new("Non-Disclosure Agreement", "Legal", "nina.fuchs", "stefan.wimmer",
        [
            new("2026-03-31", "Initial version", VersionStatus.Approved)
        ]),
        new("Data Protection Policy", "Legal", "nina.fuchs", "reviewer",
        [
            new("2026-01-27", "Initial version", VersionStatus.Approved),
            new("2026-11-10", "Contact details updated", VersionStatus.Approved)
        ]),
        new("Office Lease Summary", "Legal", "nina.fuchs", "julia.brandner",
        [
            new("2026-09-22", "Initial version", VersionStatus.Approved)
        ]),
        new("Software License Overview", "Legal", "tobias.moser", "stefan.wimmer",
        [
            new("2026-11-17", "Initial version", VersionStatus.Approved)
        ]),
        new("Backup Guideline", "IT Policies", "employee", "reviewer",
        [
            new("2026-06-23", "Initial version", VersionStatus.Rejected, "The retention period is missing."),
            new("2026-06-30", "Retention period added", VersionStatus.Approved)
        ]),
        new("Password Policy", "IT Policies", "tobias.moser", "julia.brandner",
        [
            new("2026-01-20", "Initial version", VersionStatus.Approved),
            new("2026-10-20", "Passphrases are now allowed", VersionStatus.Approved)
        ]),
        new("Incident Response Plan", "IT Policies", "tobias.moser", "reviewer",
        [
            new("2026-09-08", "Initial version", VersionStatus.Approved)
        ]),
        new("Server Maintenance Plan 2027", "IT Policies", "tobias.moser", "reviewer",
        [
            new("2026-12-17", "Initial version", VersionStatus.PendingReview)
        ]),
        new("Network Access Guideline", "IT Policies", "tobias.moser", "stefan.wimmer",
        [
            new("2026-12-02", "Initial version", VersionStatus.Rejected, "The rules for the guest network are missing.")
        ]),
        new("Audit Checklist", "Quality Management", "reviewer", "julia.brandner",
        [
            new("2026-12-17", "Initial version", VersionStatus.PendingReview)
        ]),
        new("Internal Audit Report 2026", "Quality Management", "julia.brandner", "reviewer",
        [
            new("2026-11-18", "Initial version", VersionStatus.Approved)
        ]),
        new("Complaint Handling Procedure", "Quality Management", "david.pichler", "stefan.wimmer",
        [
            new("2026-08-11", "Initial version", VersionStatus.Approved)
        ]),
        new("Supplier Evaluation 2026", "Quality Management", "david.pichler", "reviewer",
        [
            new("2026-12-01", "Initial version", VersionStatus.Approved)
        ]),
        new("Calibration Record Measuring Tools", "Quality Management", "david.pichler", "reviewer",
        [
            new("2026-12-10", "Initial version", VersionStatus.Draft)
        ]),
        new("Management Review Minutes", "Quality Management", "david.pichler", "julia.brandner",
        [
            new("2026-10-27", "Initial version", VersionStatus.Approved)
        ]),
        new("Corrective Action Report CAR-2026-014", "Quality Management", "david.pichler", "reviewer",
        [
            new("2026-12-18", "Initial version", VersionStatus.PendingReview)
        ])
    ];

    public static byte[] ReadFile(string fileName)
    {
        using var stream = typeof(DemoDocuments).Assembly.GetManifestResourceStream(fileName)
            ?? throw new InvalidOperationException($"The demo file {fileName} is missing.");
        using var content = new MemoryStream();
        stream.CopyTo(content);
        return content.ToArray();
    }
}
