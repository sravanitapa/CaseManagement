using System;
using System.Collections.Generic;
using System.Text;
using FluentValidation;

namespace CaseManagement.Application.Cases.Commands.AddEvidence;

public class AddEvidenceCommandValidator : AbstractValidator<AddEvidenceCommand>
{
    public AddEvidenceCommandValidator()
    {
        RuleFor(x => x.CaseId).NotEmpty().WithMessage("Case Id is required.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.EvidenceType).IsInEnum();
        RuleFor(x => x.CollectedBy).NotEmpty().MaximumLength(150);
    }
}
