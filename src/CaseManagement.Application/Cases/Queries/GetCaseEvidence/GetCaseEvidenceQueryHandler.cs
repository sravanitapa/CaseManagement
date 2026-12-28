using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Application.Common;
using CaseManagement.Application.Common.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CaseManagement.Application.Cases.Queries.GetCaseEvidence;

public class GetCaseEvidenceQueryHandler(IApplicationDbContext applicationDbContext)
    : IRequestHandler<GetCaseEvidenceQuery, IReadOnlyList<EvidenceItemResponse>?>
{
    public async Task<IReadOnlyList<EvidenceItemResponse>?> Handle(GetCaseEvidenceQuery request, CancellationToken cancellationToken)
    {
        var caseExists = await applicationDbContext.Cases
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.CaseId, cancellationToken);
        if (!caseExists)
        {
            return null;
        }

        var items = await applicationDbContext.EvidenceItems
            .AsNoTracking()
            .Where(e => e.CaseId == request.CaseId)
            .OrderBy(e => e.CollectedAtUtc)
            .ToListAsync(cancellationToken);

        return items.Select(e => e.ToResponse()).ToList();
    }
}
