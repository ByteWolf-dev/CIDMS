namespace Dms.Domain.Entities;

/// <summary>The logical document. The PDF files belong to its versions.</summary>
public class Document
{
    private Document() { } // used by EF Core

    public Document(string title, Guid categoryId, Guid createdById, DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        Title = title.Trim();
        CategoryId = categoryId;
        CreatedById = createdById;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public Guid CreatedById { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>Last metadata change. Uploading a version does not change it.</summary>
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public void UpdateMetadata(string title, Guid categoryId, DateTimeOffset nowUtc)
    {
        Title = title.Trim();
        CategoryId = categoryId;
        UpdatedAtUtc = nowUtc;
    }
}
