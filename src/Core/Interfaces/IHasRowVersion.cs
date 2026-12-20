namespace Dms.Core.Interfaces;

/// <summary>An update request that carries the concurrency token the client originally read.</summary>
public interface IHasRowVersion
{
    byte[] RowVersion { get; }
}
