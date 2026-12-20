namespace Dms.IntegrationTests;

/// <summary>All integration test classes share one application and database and run one after another.</summary>
[CollectionDefinition(Name)]
public class DmsCollection : ICollectionFixture<DmsFactory>
{
    public const string Name = "DMS";
}
