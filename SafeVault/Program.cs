using SafeVault.Endpoints;
using SafeVault.Extensions;
using SafeVault.Repositories;

namespace SafeVault;

public class Program
{
    protected Program() { }

    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddHttpsEnforcement();

        builder.Services.AddSqliteDatabase(builder.Configuration);
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        
        builder.Services.AddIdentityServices(builder.Configuration);
        builder.Services.AddJwtAuthentication(builder.Configuration);
        builder.Services.AddAuthorization();
        builder.Services.AddAntiforgery();

        var app = builder.Build();

        await app.InitializeSqliteDatabaseAsync();
        await app.InitializeIdentityDatabaseAsync();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();

        app.UseStaticFiles();

        app.MapUserEndpoints();
        app.MapAuthEndpoints();
        app.MapAdminEndpoints();

        await app.RunAsync();
    }
}
