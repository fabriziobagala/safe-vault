using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Dtos;
using SafeVault.Entities;
using SafeVault.Services;
using SafeVault.Tests.Fixtures;

namespace SafeVault.Tests;

[TestFixture]
public class TestAuthentication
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

    // -------------------------------------------------------------------------
    // Unit tests: Argon2PasswordHasher
    // -------------------------------------------------------------------------

    private Argon2PasswordHasher<ApplicationUser> _hasher = null!;
    private ApplicationUser _dummyUser = null!;

    [SetUp]
    public void SetUp()
    {
        _hasher = new Argon2PasswordHasher<ApplicationUser>();
        _dummyUser = new ApplicationUser { UserName = "testuser" };
    }

    [Test]
    public void HashPassword_ReturnsNonEmptyString()
    {
        // Arrange
        const string password = "SecurePassword1!";

        // Act
        var hash = _hasher.HashPassword(_dummyUser, password);

        // Assert
        Assert.That(hash, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public void HashPassword_TwoHashesForSamePassword_AreDifferent()
    {
        // Arrange
        const string password = "SecurePassword1!";

        // Act — Argon2id uses a random salt so each hash must be unique
        var hash1 = _hasher.HashPassword(_dummyUser, password);
        var hash2 = _hasher.HashPassword(_dummyUser, password);

        // Assert
        Assert.That(hash1, Is.Not.EqualTo(hash2));
    }

    [Test]
    public void VerifyHashedPassword_CorrectPassword_ReturnsSuccess()
    {
        // Arrange
        const string password = "SecurePassword1!";
        var hash = _hasher.HashPassword(_dummyUser, password);

        // Act
        var result = _hasher.VerifyHashedPassword(_dummyUser, hash, password);

        // Assert
        Assert.That(result, Is.EqualTo(PasswordVerificationResult.Success));
    }

    [Test]
    public void VerifyHashedPassword_WrongPassword_ReturnsFailed()
    {
        // Arrange
        var hash = _hasher.HashPassword(_dummyUser, "SecurePassword1!");

        // Act
        var result = _hasher.VerifyHashedPassword(_dummyUser, hash, "WrongPassword!");

        // Assert
        Assert.That(result, Is.EqualTo(PasswordVerificationResult.Failed));
    }

    [Test]
    public void VerifyHashedPassword_TamperedHash_ReturnsFailed()
    {
        // Arrange
        var hash = _hasher.HashPassword(_dummyUser, "SecurePassword1!");
        var tampered = hash[..^4] + "XXXX"; // corrupt the last 4 Base64 characters

        // Act
        var result = _hasher.VerifyHashedPassword(_dummyUser, tampered, "SecurePassword1!");

        // Assert
        Assert.That(result, Is.EqualTo(PasswordVerificationResult.Failed));
    }

    // -------------------------------------------------------------------------
    // Integration tests: /auth/register
    // -------------------------------------------------------------------------

    [Test]
    public async Task Register_WithValidData_Returns200()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new RegisterDto("newuser", "newuser@test.com", "Test@12345!", "User");

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Register_WithDuplicateUsername_Returns400()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new RegisterDto("duplicateuser", "dup@test.com", "Test@12345!", "User");
        await client.PostAsJsonAsync("/auth/register", dto);

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Register_WithWeakPassword_Returns400()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new RegisterDto("weakuser", "weak@test.com", "password", "User");

        // Act
        var response = await client.PostAsJsonAsync("/auth/register", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // -------------------------------------------------------------------------
    // Integration tests: /auth/login
    // -------------------------------------------------------------------------

    [Test]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        // Arrange
        var client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await roleManager.CreateAsync(new IdentityRole("User"));
        var user = new ApplicationUser { UserName = "loginuser", Email = "login@test.com" };
        await userManager.CreateAsync(user, "Test@12345!");
        await userManager.AddToRoleAsync(user, "User");

        var dto = new LoginDto("loginuser", "Test@12345!");

        // Act
        var response = await client.PostAsJsonAsync("/auth/login", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("token").GetString(), Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task Login_WithWrongPassword_Returns401()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser { UserName = "user401", Email = "user401@test.com" };
        await userManager.CreateAsync(user, "Test@12345!");

        var client = _factory.CreateClient();
        var dto = new LoginDto("user401", "WrongPassword!");

        // Act
        var response = await client.PostAsJsonAsync("/auth/login", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_WithNonExistentUser_Returns401()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new LoginDto("ghostuser", "Test@12345!");

        // Act
        var response = await client.PostAsJsonAsync("/auth/login", dto);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    // -------------------------------------------------------------------------
    // Integration tests: /auth/logout
    // -------------------------------------------------------------------------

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
    public async Task Logout_WithValidToken_Returns200()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "logoutuser", "logout@test.com", "Test@12345!", "User");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await client.PostAsync("/auth/logout", content: null);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Logout_WithoutToken_Returns401()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync("/auth/logout", content: null);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_RevokedToken_CannotAccessProtectedEndpoint()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "revokeduser", "revoked@test.com", "Test@12345!", "Admin");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await client.PostAsync("/auth/logout", content: null);

        // Act — reuse the same token after logout
        var response = await client.GetAsync("/admin/dashboard");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_RevokedToken_CannotLogoutAgain()
    {
        // Arrange
        var client = _factory.CreateClient();
        var token = await GetTokenAsync(client, _factory, "doublelogout", "double@test.com", "Test@12345!", "User");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await client.PostAsync("/auth/logout", content: null);

        // Act — second logout attempt with the already-revoked token
        var response = await client.PostAsync("/auth/logout", content: null);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_DoesNotInvalidateOtherUsersSessions()
    {
        // Arrange
        var client = _factory.CreateClient();

        var tokenA = await GetTokenAsync(client, _factory, "usera", "usera@test.com", "Test@12345!", "User");
        var tokenB = await GetTokenAsync(client, _factory, "userb", "userb@test.com", "Test@12345!", "Admin");

        // Log out only user A
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);
        await client.PostAsync("/auth/logout", content: null);

        // Act — user B uses their own token after A's logout
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);
        var response = await client.GetAsync("/admin/dashboard");

        // Assert — user B's session must remain valid
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }
}
