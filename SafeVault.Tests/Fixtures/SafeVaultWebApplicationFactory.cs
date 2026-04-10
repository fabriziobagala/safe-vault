using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Data;

namespace SafeVault.Tests.Fixtures;

/// <summary>
/// Custom WebApplicationFactory for integration testing the SafeVault application.
/// </summary>
public class SafeVaultWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Remove DbContextOptions<ApplicationDbContext> registered by AddIdentityServices
            var optionsDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (optionsDescriptor is not null)
                services.Remove(optionsDescriptor);

            // Remove IDbContextOptionsConfiguration<ApplicationDbContext>: this is where
            // EF Core stores the provider-specific configuration (SQLite in production).
            // Without removing it, both SQLite and InMemory providers end up registered,
            // which causes an InvalidOperationException at runtime.
            var configDescriptors = services
                .Where(d => d.ServiceType.IsGenericType
                    && d.ServiceType.GetGenericTypeDefinition() == typeof(IDbContextOptionsConfiguration<>)
                    && d.ServiceType.GenericTypeArguments[0] == typeof(ApplicationDbContext))
                .ToList();

            foreach (var descriptor in configDescriptors)
                services.Remove(descriptor);

            // The database name MUST be captured outside the lambda.
            // If Guid.NewGuid() were inside the lambda, EF Core would call it on every
            // DbContextOptions build — producing a different name (and a different empty
            // database) for each DbContext instance, making data seeded in Arrange invisible
            // to HTTP requests issued in the Act step.
            // The explicit InMemoryDatabaseRoot guarantees that all DbContext instances from
            // this factory share the same underlying data store.
            var databaseName = $"SafeVaultTestDb_{Guid.NewGuid()}";
            var databaseRoot = new InMemoryDatabaseRoot();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(databaseName, databaseRoot));
        });
    }
}
