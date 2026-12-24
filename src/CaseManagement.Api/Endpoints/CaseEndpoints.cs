using System.Security.Claims;
using CaseManagement.Api.Infrastructure;
using CaseManagement.Application.Cases;
using CaseManagement.Application.Cases.Commands.AddCaseNote;
using CaseManagement.Application.Cases.Commands.AddEvidence;
using CaseManagement.Application.Cases.Commands.CloseCase;
using CaseManagement.Application.Cases.Commands.CreateCase;
using CaseManagement.Application.Cases.Commands.DeleteCase;
using CaseManagement.Application.Cases.Commands.UpdateCase;
using CaseManagement.Application.Cases.Queries.Get;
using CaseManagement.Application.Cases.Queries.GetCaseEvidence;
using CaseManagement.Application.Cases.Queries.GetCaseNotes;
using CaseManagement.Application.Cases.Queries.List;
using CaseManagement.Application.Common.Messaging;
using CaseManagement.Infrastructure.Identity.Entities;

namespace CaseManagement.Api.Endpoints;

public static class CaseEndpoints
{
    public static IEndpointRouteBuilder MapCaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cases").WithTags("Cases");

        group.MapPost("/", async (CreateCaseCommand command, ISender mediator) =>
        {
            var caseResponse = await mediator.Send(command);
            return Results.Created($"/cases/{caseResponse.Id}", caseResponse);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapGet("/", async (ISender mediator) =>
        {
            var cases = await mediator.Send(new ListCasesQuery());
            return Results.Ok(cases);
        }).RequireAuthorization();

        group.MapGet("/{id:guid}", async (Guid id, ISender mediator) =>
        {
            var caseEntity = await mediator.Send(new GetCaseQuery(id));
            if (caseEntity is null)
            {
                return Results.NotFound();
            }

            return Results.Ok(caseEntity);
        }).RequireAuthorization();

        group.MapPut("/{id:guid}", async (Guid id, UpdateCaseRequest request, ISender mediator) =>
        {
            var command = new UpdateCaseCommand(id, request.Title, request.AssignedTo, request.DueDate, request.Synopsis);
            var updated = await mediator.Send(command);
            return updated ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapPost("/{id:guid}/CloseCaseAsync", async (Guid id, CloseCaseRequest request, ISender mediator) =>
        {
            var command = new CloseCaseCommand(id, request.EvidenceCount);
            var caseEntityStatus = await mediator.Send(command);
            return caseEntityStatus ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapDelete("/{id:guid}", async (Guid id, ISender mediator) =>
        {
            var command = new DeleteCaseCommand(id);
            var deleted = await mediator.Send(command);
            return deleted ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapPost("/{id:guid}/notes", async (Guid id, AddCaseNoteRequest request, ClaimsPrincipal user, ISender mediator) =>
        {
            // The author comes from the logged-in user's token, never from the request body.
            var authorName = GetUserName(user);
            if (string.IsNullOrWhiteSpace(authorName))
            {
                return Results.Unauthorized();
            }

            var command = new AddCaseNoteCommand(id, authorName, request.Content);
            var caseNote = await mediator.Send(command);
            return caseNote is null ? Results.NotFound() :
                                      Results.Created($"/cases/{id}/notes/{caseNote.Id}", caseNote);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapGet("/{id:guid}/notes", async (Guid id, ISender mediator) =>
        {
            var caseNotes = await mediator.Send(new GetCaseNotesQuery(id));
            return Results.Ok(caseNotes);
        }).RequireAuthorization();

        group.MapPost("/{id:guid}/evidence", async (Guid id, AddEvidenceRequest request, ClaimsPrincipal user, ISender mediator) =>
        {
            // The collector is the logged-in user, never taken from the request body.
            var collectedBy = GetUserName(user);
            if (string.IsNullOrWhiteSpace(collectedBy))
            {
                return Results.Unauthorized();
            }

            var command = new AddEvidenceCommand(id, request.Description, request.EvidenceType,
                collectedBy, request.CollectedAt.UtcDateTime);
            var item = await mediator.Send(command);
            return item is null ? Results.NotFound() :
                                  Results.Created($"/cases/{id}/evidence/{item.Id}", item);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapGet("/{id:guid}/evidence", async (Guid id, ISender mediator) =>
        {
            var evidence = await mediator.Send(new GetCaseEvidenceQuery(id));
            return evidence is null ? Results.NotFound() : Results.Ok(evidence);
        }).RequireAuthorization();

        return app;
    }

    private static string? GetUserName(ClaimsPrincipal user)
    {
        var name = user.FindFirst("name")?.Value;
        return string.IsNullOrWhiteSpace(name) ? user.FindFirst("email")?.Value : name;
    }
}
