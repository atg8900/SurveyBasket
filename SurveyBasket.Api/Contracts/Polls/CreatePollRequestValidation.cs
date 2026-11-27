using FluentValidation;

namespace SurveyBasket.Api.Contracts.Polls
{
    public class CreatePollRequestValidation : AbstractValidator<CreatePollRequest>
    {
        public CreatePollRequestValidation()
        {
            //title is required & at least to be 4 char & at max to be 10 char
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("add a title") //write your own error message 
                .Length(4, 10);

            RuleFor(x => x.Summary)
                .NotEmpty().WithMessage("add {PropertyName}")
                .Length(4, 100);

            RuleFor(x => x.StartsAt)
           .NotEmpty()
           .GreaterThanOrEqualTo(DateOnly.FromDateTime(DateTime.Today));

            RuleFor(x => x.EndsAt)
                .NotEmpty()
                .GreaterThanOrEqualTo(x => x.StartsAt)
                .WithMessage("{PropertyName} must be greater than or equals start date ");

        }
    }
}
