using FluentValidation;
using MediatR;


namespace TmsApi.Application.Behaviors;


#pragma warning disable CS8714
public class ValidationBehavior<TRequest, TResponse>(
#pragma warning restore CS8714
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
{

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {

        if (!validators.Any())
        {
            return await next();
        }


        var context = new ValidationContext<TRequest>(request);


        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(result => result.Errors)
            .Where(error => error != null)
            .ToList();


        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }


        return await next();
    }
}