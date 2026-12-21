using System;
using System.Collections.Generic;
using System.Text;
using CaseManagement.Application.Common.Messaging;
using FluentValidation;

namespace CaseManagement.Application.Common.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        if (validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);

            var validationResults = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken))).ConfigureAwait(false);

            var failures = validationResults.Where(r => r.Errors.Count > 0).SelectMany(r => r.Errors).ToList();

            if (failures.Count > 0)
            {
                throw new FluentValidation.ValidationException(failures);
            }
        }
        return await next().ConfigureAwait(false);
    }
}
