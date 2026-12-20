namespace Dms.Domain.Entities;

/// <summary>
/// The PDF bytes of one version. Stored in the DocumentVersions table, but mapped as its own class
/// so that EF Core only loads the bytes when a query explicitly asks for them.
/// </summary>
public class DocumentFile
{
    private DocumentFile() { } // used by EF Core

    public DocumentFile(Guid versionId, byte[] content)
    {
        Id = versionId;
        Content = content;
    }

    public Guid Id { get; private set; }
    public byte[] Content { get; private set; } = [];
}
