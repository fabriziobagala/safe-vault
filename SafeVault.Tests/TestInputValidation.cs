using SafeVault.Helpers;

namespace SafeVault.Tests;

[TestFixture]
public class TestInputValidation
{
    [TestCase("'; DROP TABLE Users; --")]
    [TestCase("1 OR 1=1")]
    [TestCase("admin'--")]
    [TestCase("\" OR \"\"=\"")]
    public void TestForSQLInjection(string malicious)
    {
        // Act
        string sanitized = SanitizationHelpers.SanitizeText(malicious);

        // Assert
        Assert.That(sanitized, Does.Not.Contain("'"));
        Assert.That(sanitized, Does.Not.Contain("\""));
    }

    [TestCase("<script>alert('XSS');</script>")]
    [TestCase("<img src=x onerror=\"alert('XSS')\">")]
    [TestCase("javascript:alert('XSS')")]
    public void TestForXSS(string malicious)
    {
        // Act
        string sanitized = SanitizationHelpers.SanitizeText(malicious);

        // Assert
        Assert.That(sanitized, Does.Not.Contain("<"));
        Assert.That(sanitized, Does.Not.Contain(">"));
        Assert.That(sanitized.ToLower(), Does.Not.Contain("script"));
        Assert.That(sanitized.ToLower(), Does.Not.Contain("onerror"));
        Assert.That(sanitized.ToLower(), Does.Not.Contain("onclick"));
    }
}
