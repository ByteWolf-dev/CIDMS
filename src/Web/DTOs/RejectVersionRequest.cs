namespace Dms.Web.DTOs;

public record RejectVersionRequest(string Reason, byte[] RowVersion);
