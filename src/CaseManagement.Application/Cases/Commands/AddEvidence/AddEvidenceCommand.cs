using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Application.Common.Messaging;
using CaseManagement.Domain.Cases;

namespace CaseManagement.Application.Cases.Commands.AddEvidence;

public record AddEvidenceCommand(
    Guid CaseId,
    string Description,
    EvidenceType EvidenceType,
    string CollectedBy,
    DateTime CollectedAtUtc) : IRequest<EvidenceItemResponse?>;

