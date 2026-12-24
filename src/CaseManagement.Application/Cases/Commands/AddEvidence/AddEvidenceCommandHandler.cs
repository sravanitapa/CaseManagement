using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Application.Common;
using CaseManagement.Application.Common.Messaging;

namespace CaseManagement.Application.Cases.Commands.AddEvidence;

public class AddEvidenceCommandHandler(IApplicationDbContext applicationDbContext) :
    IRequestHandler<AddEvidenceCommand, EvidenceItemResponse?>
{
    public async Task<EvidenceItemResponse?> Handle(AddEvidenceCommand request, CancellationToken cancellationToken)
    {
        var caseEntity = await applicationDbContext.Cases.FindAsync(new object[] { request.CaseId }, cancellationToken);
        if (caseEntity is null)
        {
            return null;
        }

        var item = caseEntity.AddEvidence(request.Description, request.EvidenceType, request.CollectedBy, request.CollectedAtUtc);
        await applicationDbContext.SaveChangesAsync(cancellationToken);

        return item.ToResponse();
    }

}
