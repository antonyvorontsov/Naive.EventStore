using FluentValidation;

namespace Cinema.Application;

internal sealed class BookSeatValidator : AbstractValidator<BookSeat>
{
    public BookSeatValidator()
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
