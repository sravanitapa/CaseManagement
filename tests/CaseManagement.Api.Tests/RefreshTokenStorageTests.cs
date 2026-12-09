using System.Net;
using System.Net.Http.Json;
using CaseManagement.Api.Auth.DTOs;
using CaseManagement.Infrastructure.Identity;
using CaseManagement.Infrastructure.Identity.Entities;
using CaseManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CaseManagement.Api.Tests;

// Checks what is actually saved in the database: only hashes of refresh tokens,
// never the tokens themselves.
public class RefreshTokenStorageTests : IClassFixture<CaseManagementApiFactory>
{
    private readonly CaseManagementApiFactory _factory;
    private readonly HttpClient _client;

    public RefreshTokenStorageTests(CaseManagementApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<AuthResponse> RegisterAndLoginAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        const string password = "Passw0rd!123";

        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("Test", "User", email, password));

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, password));

        var body = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(body);
        return body!;
    }

    private async Task<List<RefreshToken>> GetStoredTokensAsync(string userId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId).ToListAsync();
    }

    [Fact]
    public async Task Login_StoresOnlyTheHashOfTheRefreshToken()
    {
        var login = await RegisterAndLoginAsync();

        var stored = await GetStoredTokensAsync(login.UserId);

        var row = Assert.Single(stored);
        Assert.NotEqual(login.RefreshToken, row.Token);
        Assert.Equal(RefreshTokenHasher.Hash(login.RefreshToken), row.Token);
    }

    [Fact]
    public async Task Refresh_StoresHashesOfBothTheOldAndTheNewToken()
    {
        var login = await RegisterAndLoginAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshRequest(login.RefreshToken));
        var refreshed = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(refreshed);

        var stored = await GetStoredTokensAsync(login.UserId);

        Assert.Equal(2, stored.Count);
        Assert.DoesNotContain(stored, t => t.Token == login.RefreshToken || t.Token == refreshed!.RefreshToken);
        Assert.DoesNotContain(stored, t => t.ReplacedByToken == refreshed!.RefreshToken);

        var oldRow = Assert.Single(stored, t => t.Token == RefreshTokenHasher.Hash(login.RefreshToken));
        Assert.Equal(RefreshTokenHasher.Hash(refreshed!.RefreshToken), oldRow.ReplacedByToken);
        Assert.Contains(stored, t => t.Token == RefreshTokenHasher.Hash(refreshed.RefreshToken));
    }

    [Fact]
    public async Task Refresh_UsingTheStoredHashAsTheToken_ReturnsUnauthorized()
    {
        // The point of hashing: someone who can read the database must not be
        // able to use what they find there to get new access tokens.
        var login = await RegisterAndLoginAsync();
        var storedHash = Assert.Single(await GetStoredTokensAsync(login.UserId)).Token;

        var response = await _client.PostAsJsonAsync("/api/auth/refresh",
            new RefreshRequest(storedHash));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Refresh_WithBlankToken_ReturnsUnauthorized(string token)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(token));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Revoke_WithBlankToken_ReturnsNotFound(string token)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/revoke", new RevokeRequest(token));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
