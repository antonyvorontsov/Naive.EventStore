using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Cinema.Api;

internal sealed class RequestValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        foreach (var argument in context.Arguments)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (http.RequestServices.GetService(validatorType) is not IValidator validator)
            {
                continue;
            }

            var input = new ValidationContext<object>(argument);
            var validation = await validator.ValidateAsync(input, http.RequestAborted);
            if (!validation.IsValid)
            {
                return Results.BadRequest(validation.Errors[0].ErrorMessage);
            }
        }

        return await next(context);
    }
}
