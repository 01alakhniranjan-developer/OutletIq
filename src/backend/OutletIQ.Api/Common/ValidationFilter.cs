using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace OutletIQ.Api.Common;

/// <summary>
/// Runs the FluentValidation validator (if one is registered) for every action argument before
/// the action executes. Controllers therefore never contain validation code, and an invalid
/// request becomes a 400 through <see cref="GlobalExceptionHandler"/>.
/// </summary>
internal sealed class ValidationFilter(IServiceProvider services) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;
            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (services.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            if (!result.IsValid) throw new ValidationException(result.Errors);
        }

        await next();
    }
}
