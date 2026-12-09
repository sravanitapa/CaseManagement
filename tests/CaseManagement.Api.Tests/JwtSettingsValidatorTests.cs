using CaseManagement.Api.Infrastructure;
using CaseManagement.Infrastructure.Identity;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CaseManagement.Api.Tests;

// Pure unit tests - no Docker or database needed. They protect the rule that a
// missing, short or demo signing key must never be accepted outside Development.
public class JwtSettingsValidatorTests
{
    private const string DemoKey = "this-is-a-demo-key-for-local-development-only-do-not-use-in-production";

    private static JwtSettings ValidSettings(string? key = null) => new()
    {
        Key = key ?? new string('k', 48),
        Issuer = "casemanagement-api",
        Audience = "casemanagement-clients",
        ExpiryMinutes = 15,
        RefreshTokenDays = 7
    };

    private static JwtSettingsValidator CreateValidator(string environmentName) =>
        new(new TestHostEnvironment(environmentName));

    [Fact]
    public void ValidSettings_InProduction_Succeed()
    {
        var result = CreateValidator("Production").Validate(null, ValidSettings());

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingKey_Fails(string key)
    {
        var result = CreateValidator("Production").Validate(null, ValidSettings(key));

        Assert.True(result.Failed);
        Assert.Contains("JwtSettings:Key is missing", result.FailureMessage);
    }

    [Fact]
    public void Key_With31Bytes_Fails()
    {
        var result = CreateValidator("Production").Validate(null, ValidSettings(new string('k', 31)));

        Assert.True(result.Failed);
        Assert.Contains("at least 32 bytes", result.FailureMessage);
    }

    [Fact]
    public void Key_With32Bytes_Succeeds()
    {
        var result = CreateValidator("Production").Validate(null, ValidSettings(new string('k', 32)));

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void DemoKey_OutsideDevelopment_Fails(string environmentName)
    {
        var result = CreateValidator(environmentName).Validate(null, ValidSettings(DemoKey));

        Assert.True(result.Failed);
        Assert.Contains("demo key", result.FailureMessage);
    }

    [Fact]
    public void DemoKey_InDevelopment_Succeeds()
    {
        var result = CreateValidator("Development").Validate(null, ValidSettings(DemoKey));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void MissingIssuerAndAudience_Fail()
    {
        var settings = ValidSettings();
        settings.Issuer = "";
        settings.Audience = "";

        var result = CreateValidator("Production").Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("JwtSettings:Issuer", result.FailureMessage);
        Assert.Contains("JwtSettings:Audience", result.FailureMessage);
    }

    [Fact]
    public void NonPositiveLifetimes_Fail()
    {
        var settings = ValidSettings();
        settings.ExpiryMinutes = 0;
        settings.RefreshTokenDays = 0;

        var result = CreateValidator("Production").Validate(null, settings);

        Assert.True(result.Failed);
        Assert.Contains("ExpiryMinutes", result.FailureMessage);
        Assert.Contains("RefreshTokenDays", result.FailureMessage);
    }

    // Minimal stand-in for the hosting environment, so the tests need no web host.
    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "CaseManagement.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
