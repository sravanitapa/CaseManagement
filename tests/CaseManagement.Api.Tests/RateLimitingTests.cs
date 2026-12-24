using System.Net;
using System.Net.Http.Json;
using CaseManagement.Api.Auth.DTOs;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CaseManagement.Api.Tests;

public class RateLimitingTests : IClassFixture<CaseManagementApiFactory>
{
    private readonly CaseManagementApiFactory _factory;

    public RateLimitingTests(CaseManagementApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_AfterTooManyRequests_ReturnsTooManyRequests()
    {
        //A copy of the test host with a  very low limit: 3 requests per minute.
        await using var limitedFactory = _factory.WithWebHostBuilder(builder =>
                                        builder.ConfigureAppConfiguration((_, config) =>
                                        config.AddInMemoryCollection(new Dictionary<string, string?>
                                        {
                                            ["RateLimiting:AuthPermitLimit"] = "3",
                                            ["RateLimiting:WindowSeconds"] = "60"
                                        })));
        var client = limitedFactory.CreateClient();
        var body = new LoginRequest("nobody@example.com", "WrongPassw0rd!");

        //The first 3 requests are allowed (the user doesn't exist, so each returns 401).
        for (var i = 0; i < 3; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", body);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        //The 4th request in the same minute is rejected by the rate limiter.
        var limited = await client.PostAsJsonAsync("/api/auth/login", body);

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }
}
