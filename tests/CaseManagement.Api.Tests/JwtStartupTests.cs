using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CaseManagement.Api.Tests;

// Boots the real API in the Production environment and checks that it refuses to
// start with a bad signing key. No database is needed because the app stops
// during startup validation, before any database work happens.
public class JwtStartupTests
{
    private const string DemoKey = "this-is-a-demo-key-for-local-development-only-do-not-use-in-production";

    private static WebApplicationFactory<Program> CreateProductionFactory(string? jwtKey) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var settings = new Dictionary<string, string?>
                {
                    // Dummy value: the app stops at startup validation before using it.
                    ["ConnectionStrings:casesdb"] = "Host=localhost;Database=unused;Username=unused;Password=unused"
                };
                if (jwtKey is not null)
                {
                    settings["JwtSettings:Key"] = jwtKey;
                }
                config.AddInMemoryCollection(settings);
            });
        });

    [Fact]
    public void Startup_InProduction_WithoutSigningKey_Fails()
    {
        using var factory = CreateProductionFactory(jwtKey: null);

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("JwtSettings:Key is missing", exception.ToString());
    }

    [Fact]
    public void Startup_InProduction_WithDemoKey_Fails()
    {
        using var factory = CreateProductionFactory(DemoKey);

        var exception = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("demo key", exception.ToString());
    }
}
