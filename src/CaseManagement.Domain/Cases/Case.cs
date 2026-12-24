using System;
using System.Collections.Generic;
using System.Text;

namespace CaseManagement.Domain.Cases;

public sealed class Case : Entity
{
    //EF Core needs a parameterless constructor.keeping it private means the
    //rest of the application cannot create a Case in an invalid state.
    private Case()
    {
    }

    private Case(string title, string assignedTo, DateTime dueDate, CaseStatus caseStatus, string synopsis)
    {
        Title = title;
        AssignedTo = assignedTo;
        CreatedAtUtc = DateTime.UtcNow;
        CaseStatus = caseStatus;
        Synopsis = synopsis;
        DueDate = dueDate;
    }
    private readonly List<CaseNote> _caseNotes = new();
    public string Title { get; private set; } = default!;//Set by the Create() factory; suppresses the nullable warning.
    //public string Description { get; private set; } = default!;
    public CaseStatus CaseStatus { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public string AssignedTo { get; private set; } = default!;
    public double? RiskScore { get; private set; }
    public int EvidenceCount { get; private set; }
    public string Synopsis { get; private set; } = default!;
    public DateTime DueDate { get; private set; }
    public IReadOnlyCollection<CaseNote> CaseNotes => _caseNotes.AsReadOnly();
    private readonly List<EvidenceItem> _evidenceItems = new();
    public IReadOnlyCollection<EvidenceItem> EvidenceItems => _evidenceItems.AsReadOnly();

    //A factory method is the only way to build a Case.It enforces the rules
    //that must always be true,so an invalid Case can never exist.
    public static Case Create(string title, string assignedTo, DateTime dueDate, CaseStatus caseStatus, string synopsis)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A case must have a title.");
        }
        if (string.IsNullOrEmpty(assignedTo))
        {
            throw new DomainException("A case must have AssignedTo to Analyst");
        }

        return new Case(title.Trim(), assignedTo.Trim(), dueDate, caseStatus, synopsis?.Trim() ?? string.Empty);
    }

    public void UpdateDetails(string title, string assignedTo, DateTime dueDate, string synopsis)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A case must have a title.");
        }

        Title = title;
        AssignedTo = assignedTo;
        DueDate = dueDate;
        Synopsis = synopsis?.Trim() ?? string.Empty;
    }

    public void StartInvestigation()
    {
        if (CaseStatus != CaseStatus.Open)
        {
            throw new DomainException("Only open cases can start investigation");
        }
        CaseStatus = CaseStatus.InProgress;
    }

    public void CloseCase(int evidenceCount)
    {
        if (CaseStatus == CaseStatus.Closed)
        {
            throw new DomainException("Case is already closed.");
        }
        if (evidenceCount <= 0)
        {
            throw new DomainException("Cannot close a case without evidence");
        }
        EvidenceCount = evidenceCount;
        CaseStatus = CaseStatus.Closed;
    }

    public CaseNote AddCaseNote(string authorName, string note)
    {
        if (string.IsNullOrWhiteSpace(authorName))
        {
            throw new DomainException("Author name cannot be empty.");
        }
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new DomainException("Note cannot be empty.");
        }
        var caseNote = new CaseNote(Id, authorName.Trim(), note.Trim());
        _caseNotes.Add(caseNote);
        return caseNote;
    }

    public EvidenceItem AddEvidence(string description, EvidenceType evidenceType, string collectedBy, DateTime collectedAtUtc)
    {
        if (CaseStatus == CaseStatus.Closed)
        {
            throw new DomainException("Cannot add evidence to a closed case.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Evidence description cannot be empty.");
        }
        if (string.IsNullOrWhiteSpace(collectedBy))
        {
            throw new DomainException("Collected by cannot be empty.");
        }
        if (collectedAtUtc > DateTime.UtcNow)
        {
            throw new DomainException("Evidence cannot be collected in the future.");
        }

        var item = new EvidenceItem(Id, description.Trim(), evidenceType,
            collectedBy.Trim(), collectedAtUtc);
        _evidenceItems.Add(item);
        return item;
    }

}

