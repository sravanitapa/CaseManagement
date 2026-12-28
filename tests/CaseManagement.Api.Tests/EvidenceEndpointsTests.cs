using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CaseManagement.Api.Auth.DTOs;
using CaseManagement.Application.Cases;
using CaseManagement.Application.Cases.Commands.CreateCase;
using CaseManagement.Domain.Cases;
using Xunit;

namespace CaseManagement.Api.Tests;

public class EvidenceEndpointsTests : IClassFixture<CaseManagementApiFactory>
{
    private readonly HttpClient _client;

    public EvidenceEndpointsTests(CaseManagementApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task AuthenticateAsAdminAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@casemanagement.local", "Admin123!"));
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
    }

    private static CreateCaseCommand NewCase() => new("Test Case " + Guid.NewGuid(), "John Smith",
        DateTime.UtcNow.AddDays(7), CaseStatus.Open, "Synopsis");

    private static AddEvidenceRequest NewEvidence(string description = "Laptop from office 4") =>
        new(description, EvidenceType.Digital, DateTimeOffset.UtcNow.AddHours(-2));

    private async Task<Guid> CreateCaseAsync()
    {
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();
        return caseResponse!.Id;
    }

    [Fact]
    public async Task AddEvidence_WithoutAuth_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/evidence", NewEvidence());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddEvidence_AsNonAdmin_ReturnsForbidden()
    {
        var register = new RegisterRequest("Regular", "User", $"user-{Guid.NewGuid():N}@test.local", "Passw0rd!123");
        await _client.PostAsJsonAsync("/api/auth/register", register);
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(register.Email, register.Password));
        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);

        var response = await _client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/evidence", NewEvidence());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddEvidence_AsAdmin_ReturnsCreated_AndCollectorComesFromToken()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();

        var response = await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence());
        var item = await response.Content.ReadFromJsonAsync<EvidenceItemResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Default Admin", item!.CollectedBy);
        Assert.Equal("Digital", item.EvidenceType);
        Assert.Equal(caseId, item.CaseId);
    }

    [Fact]
    public async Task AddEvidence_ToUnknownCase_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/evidence", NewEvidence());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddEvidence_WithEmptyDescription_ReturnsBadRequest()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();

        var response = await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence(description: ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddEvidence_WithFutureDate_ReturnsBadRequest()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();

        var response = await _client.PostAsJsonAsync($"/cases/{caseId}/evidence",
            new AddEvidenceRequest("Future item", EvidenceType.Physical, DateTimeOffset.UtcNow.AddDays(1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetEvidence_ReturnsAllItemsForCase()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();
        await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence("First item"));
        await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence("Second item"));

        var response = await _client.GetAsync($"/cases/{caseId}/evidence");
        var items = await response.Content.ReadFromJsonAsync<List<EvidenceItemResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, items!.Count);
    }

    [Fact]
    public async Task GetEvidence_ForUnknownCase_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.GetAsync($"/cases/{Guid.NewGuid()}/evidence");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddEvidence_ToClosedCase_ReturnsBadRequest()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();
        await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence());
        var close = await _client.PostAsync($"/cases/{caseId}/CloseCaseAsync", null);
        Assert.Equal(HttpStatusCode.NoContent, close.StatusCode);

        var response = await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence("Evidence that does not exist"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCase_ShowsEvidenceCountFromAddedEvidence()
    {
        await AuthenticateAsAdminAsync();
        var caseId = await CreateCaseAsync();
        await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence("First item"));
        await _client.PostAsJsonAsync($"/cases/{caseId}/evidence", NewEvidence("Second item"));

        var response = await _client.GetAsync($"/cases/{caseId}");
        var body = await response.Content.ReadFromJsonAsync<CaseResponse>();

        Assert.Equal(2, body!.EvidenceCount);
    }

}
