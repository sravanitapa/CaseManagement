using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using CaseManagement.Api.Auth.DTOs;
using CaseManagement.Application.Cases;
using CaseManagement.Application.Cases.Commands.CreateCase;
using CaseManagement.Domain.Cases;
using Xunit;

namespace CaseManagement.Api.Tests;

public class CaseEndpointsTests : IClassFixture<CaseManagementApiFactory>
{
    private readonly HttpClient _client;

    public CaseEndpointsTests(CaseManagementApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task AuthenticateAsAdminAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admin@casemanagement.local", "Admin123!"));
        var body = await response.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", body!.Token);
    }

    private static CreateCaseCommand NewCase() => new("Test Case " + Guid.NewGuid(), "John Smith", DateTime.UtcNow.AddDays(7),
        CaseStatus.Open, "Synopsis");

    [Fact]
    public async Task CreateCase_WithoutAuth_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/cases", NewCase());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCase_AsAdmin_ReturnsCreated()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.PostAsJsonAsync("/cases", NewCase());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCase_WithValidData_ReturnsNoContent()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();

        var response = await _client.PutAsJsonAsync($"/cases/{caseResponse!.Id}",
            new UpdateCaseRequest("Update Title", "John Doe", DateTime.UtcNow.AddDays(14), CaseStatus.Open, "Updated"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCase_WithUnknownId_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.PutAsJsonAsync($"/cases/{Guid.NewGuid()}",
            new UpdateCaseRequest("Title", "Jane Doe", DateTime.UtcNow.AddDays(14), CaseStatus.Open, "Synopsis"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CloseCase_WithEvidence_ReturnsNoContent()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();
        await _client.PostAsJsonAsync($"/cases/{caseResponse!.Id}/evidence",
            new AddEvidenceRequest("Laptop from office 4", EvidenceType.Digital, DateTimeOffset.UtcNow.AddHours(-2)));

        var response = await _client.PostAsync($"/cases/{caseResponse.Id}/CloseCaseAsync", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task CloseCase_WithoutEvidence_ReturnsBadRequest()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();

        var response = await _client.PostAsync($"/cases/{caseResponse!.Id}/CloseCaseAsync", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CloseCase_WithUnknownId_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.PostAsync($"/cases/{Guid.NewGuid()}/CloseCaseAsync", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCase_RemovesCase_ReturnsNoContent()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();

        var response = await _client.DeleteAsync($"/cases/{caseResponse!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCase_WithUnknownId_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.DeleteAsync($"/cases/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddNote_ToExistingCase_ReturnCreated()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();

        var response = await _client.PostAsJsonAsync($"/cases/{caseResponse!.Id}/notes",
            new AddCaseNoteRequest("Initial note"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task AddNote_WithUnknownCaseId_ReturnsNotFound()
    {
        await AuthenticateAsAdminAsync();

        var response = await _client.PostAsJsonAsync($"/cases/{Guid.NewGuid()}/notes",
            new AddCaseNoteRequest("Note."));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetNotes_ReturnsAllNotesForCase()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();
        await _client.PostAsJsonAsync($"/cases/{caseResponse!.Id}/notes",
            new AddCaseNoteRequest("First note"));

        await _client.PostAsJsonAsync($"/cases/{caseResponse!.Id}/notes",
           new AddCaseNoteRequest("Second note"));

        var response = await _client.GetAsync($"/cases/{caseResponse.Id}/notes");
        var notes = await response.Content.ReadFromJsonAsync<List<CaseNoteResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, notes!.Count);
    }

    [Fact]
    public async Task AddNote_UsesAuthorFromToken_IgnoresAuthorInBody()
    {
        await AuthenticateAsAdminAsync();
        var created = await _client.PostAsJsonAsync("/cases", NewCase());
        var caseResponse = await created.Content.ReadFromJsonAsync<CaseResponse>();

        //The body tries to claim a different author; the server should ignore it.
        var response = await _client.PostAsJsonAsync($"/cases/{caseResponse!.Id}/notes",
            new { authorName = "Someone Else", content = "Spoof attempt" });
        var note = await response.Content.ReadFromJsonAsync<CaseNoteResponse>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Default Admin", note!.AuthorName);
    }
}
