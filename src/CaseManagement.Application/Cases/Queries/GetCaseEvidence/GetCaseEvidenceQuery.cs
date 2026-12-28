using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Application.Common.Messaging;

namespace CaseManagement.Application.Cases.Queries.GetCaseEvidence;

public record GetCaseEvidenceQuery(Guid CaseId) : IRequest<IReadOnlyList<EvidenceItemResponse>?>;

