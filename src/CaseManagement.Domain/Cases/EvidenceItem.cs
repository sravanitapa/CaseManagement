using System;
using System.Collections.Generic;
using System.Text;

namespace CaseManagement.Domain.Cases;

public class EvidenceItem : Entity
{
    public Guid CaseId { get; private set; }
    public string Description { get; private set; } = default!;
    public EvidenceType EvidenceType { get; private set; }
    public string CollectedBy { get; private set; } = default!;
    public DateTime CollectedAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private EvidenceItem()
    {

    }

    internal EvidenceItem(Guid caseId, string description, EvidenceType evidenceType, string collectedBy,
        DateTime collectedAtUtc)
    {
        CaseId = caseId;
        Description = description;
        EvidenceType = evidenceType;
        CollectedBy = collectedBy;
        CollectedAtUtc = collectedAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }
}
