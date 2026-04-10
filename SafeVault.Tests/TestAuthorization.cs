using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Dtos;
using SafeVault.Entities;
using SafeVault.Tests.Fixtures;

namespace SafeVault.Tests;

[TestFixture]
public class TestAuthorization
{
    private SafeVaultWebApplicationFactory _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new SafeVaultWebApplicationFactory();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _factory.DisposeAsync();
    }

    // Seeds a user with the given role and returns a valid JWT token
    private static async Task<string> GetTokenAsync(
        HttpClient client,
        SafeVaultWebApplicationFactory factory,
        string username,
        string email,
        string password,
        string role)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole(role));

        var user = new ApplicationUser { UserName = username, Email = email };
        await userManager.CreateAsync(user, password);
        await userManager.AddToRoleAsync(user, role);

        var response = await client.PostAsJsonAsync("/auth/login", new LoginDto(username, password));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    [Test]
    public async Task AdminDashboard_WithoutToken_Returns401()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/admin/dashboard");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AdminDashboard_WithUserRoleToken_Returns403()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "regularuser", "regular@test.com", "Test@12345!", "User");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/admin/dashboard");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task AdminDashboard_WithAdminRoleToken_Returns200()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "adminuser", "adminuser@test.com", "Test@12345!", "Admin");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/admin/dashboard");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task UserProfile_WithUserRoleToken_Returns200()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "profileuser", "profile@test.com", "Test@12345!", "User");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/admin/profile");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task UserProfile_WithoutToken_Returns401()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/admin/profile");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task AdminDashboard_AdminCanAccessProfileToo_Returns200()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "adminprofile", "adminprofile@test.com", "Test@12345!", "Admin");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.GetAsync("/admin/profile");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
