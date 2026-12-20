using Dms.Core.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dms.IntegrationTests;

/// <summary>Starts the real application with its own SQL Server database, which is deleted afterwards.</summary>
public class DmsFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Test-Password-1!";

    private readonly string _connectionString = CreateConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing"); // no development seeding
        builder.UseSetting("ConnectionStrings:Dms", _connectionString);
    }

    public async Task InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DmsDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAccountsAndCategoriesAsync(Password);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DmsDbContext>().Database.EnsureDeletedAsync();
        }
        await DisposeAsync();
    }

    public async Task<T> QueryAsync<T>(Func<DmsDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<DmsDbContext>());
    }

    private static string CreateConnectionString()
    {
        var configured = new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly)
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString("Dms")
            ?? throw new InvalidOperationException(
                "Integration tests need SQL Server. Set ConnectionStrings:Dms as described in README.md.");

        // Same server as development, but always a new database name.
        return new SqlConnectionStringBuilder(configured)
        {
            InitialCatalog = $"DmsTests_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}
