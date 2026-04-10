using System.Net;
using SafeVault.Tests.Fixtures;

namespace SafeVault.Tests;

[TestFixture]
public class TestSecurityAttacks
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

    // Sql injection in username
    [TestCase("'; DROP TABLE Users; --", "valid@test.com")]
    [TestCase("1 OR 1=1", "valid@test.com")]
    [TestCase("admin'--", "valid@test.com")]
    [TestCase("\" OR \"\"=\"", "valid@test.com")]
    // Sql injection in email
    [TestCase("1; SELECT * FROM Users", "valid@test.com")]
    [TestCase("validuser", "' OR '1'='1")]
    [TestCase("validuser", "a@b.com' OR 1=1--")]
    [TestCase("validuser", "'; DROP TABLE Users; --")]
    // XSS in username
    [TestCase("<script>alert('XSS')</script>", "valid@test.com")]
    [TestCase("<img src=x onerror=\"alert('XSS')\">", "valid@test.com")]
    [TestCase("javascript:alert('XSS')", "valid@test.com")]
    [TestCase("<svg onload=alert(1)>", "valid@test.com")]
    [TestCase("</title><script>alert(1)</script>", "valid@test.com")]
    // XSS in email
    [TestCase("validuser", "<script>alert('XSS')</script>")]
    [TestCase("validuser", "javascript:alert(1)")]
    [TestCase("validuser", "user@domain.com<script>")]
    public async Task Submit_AttackVectorsInParams_Returns400(string username, string email)
    {
        // Arrange
        var client = _factory.CreateClient();
        var form = new FormUrlEncodedContent([
            new("Username", username),
            new("Email",    email)
        ]);

        // Act
        var response = await client.PostAsync("/submit", form);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // Sql injection in route
    [TestCase("'; DROP TABLE Users; --")]
    [TestCase("1 OR 1=1")]
    [TestCase("admin'--")]
    [TestCase("\" OR \"\"=\"")]
    [TestCase("1; SELECT * FROM Users")]
    // XSS in route
    [TestCase("<script>alert('XSS')</script>")]
    [TestCase("<img src=x onerror=alert(1)>")]
    [TestCase("javascript:alert('XSS')")]
    [TestCase("<svg onload=alert(1)>")]
    public async Task GetUser_AttackVectorsInRoute_Returns400(string username)
    {
        // Arrange
        var client = _factory.CreateClient();
        var encodedUsername = Uri.EscapeDataString(username);

        // Act
        var response = await client.GetAsync($"/users/{encodedUsername}");

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
