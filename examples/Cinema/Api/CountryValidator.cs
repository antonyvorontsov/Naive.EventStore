using System.Threading.Tasks;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace Cinema.Api;

internal sealed class CountryValidator : AbstractValidator<string>
{
    public CountryValidator()
    {
        RuleFor(code => code)
            .Matches(@"\A[A-Za-z]{2}\z")
            .WithMessage("Supply a two-letter country code in X-User-Country.");
    }
}

internal sealed class CountryFilter(CountryValidator validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        var country = request.Headers[RequestMetadataEnricher.CountryHeader].ToString();
        var result = await validator.ValidateAsync(country, context.HttpContext.RequestAborted);
        if (!result.IsValid)
        {
            return Results.BadRequest(result.Errors[0].ErrorMessage);
        }

        return await next(context);
    }
}
