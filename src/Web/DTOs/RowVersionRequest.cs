namespace Dms.Web.DTOs;

/// <summary>The concurrency token the client last read. Used for delete, submit and approve.</summary>
public class RowVersionRequest
{
    public byte[] RowVersion { get; set; } = [];
}
