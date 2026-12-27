using FluentValidation;

namespace Cinema.Api.Models.Requests.Validators;

internal sealed class BookSeatRequestValidator : AbstractValidator<BookSeatRequest>
{
    public BookSeatRequestValidator()
    {
        RuleFor(request => request.RequestId)
            .NotEmpty()
            .Matches(@"\A[a-zA-Z0-9_-]+\z")
            .WithMessage("Use letters A-Z, digits, hyphens or underscores for request_id.")
            .WithName("request_id");
        RuleFor(request => request.Movie).NotEmpty();
        RuleFor(request => request.Seat).NotEmpty();
    }
}
