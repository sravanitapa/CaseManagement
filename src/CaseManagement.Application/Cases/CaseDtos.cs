using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Domain.Cases;

namespace CaseManagement.Application.Cases;

public record CreateCaseRequest(
    string Title,
    string AssignedTo,
    DateTime DueDate,
    CaseStatus CaseStatus,
    string Synopsis);

public record UpdateCaseRequest(
    string Title,
    string AssignedTo,
    DateTime DueDate,
    CaseStatus CaseStatus,
    string Synopsis);

public record CloseCaseRequest(int EvidenceCount);

public record CaseResponse(
    Guid Id,
    string Title,
    string AssignedTo,
    DateTime DueDate,
    string CaseStatus,
    string Synopsis,
    int EvidenceCount);

public record CaseNoteResponse(
    Guid Id,
    Guid CaseId,
    string AuthorName,
    string Content,
    DateTime CreatedAtUtc);

public record AddCaseNoteRequest(
    string Content);// CaseId comes from the route; the author comes from the JWT.

public record AddEvidenceRequest(
    string Description,
    EvidenceType EvidenceType,
    DateTimeOffset CollectedAt);//CollectedBy comes from the JWT; CaseId from the route.

public record EvidenceItemResponse(
    Guid Id,
    Guid CaseId,
    string Description,
    string EvidenceType,
    string CollectedBy,
    DateTime CollectedAtUtc,
    DateTime CreatedAtUtc);

