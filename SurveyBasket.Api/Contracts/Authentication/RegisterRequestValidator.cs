using FluentValidation;

namespace SurveyBasket.Api.Contracts.Authentication
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            // Email validation
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email must be in a valid format.");

            RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .Matches(RegexPatterns.Password).WithMessage("password at least must be 8-digits and a complex password");

            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage("first name  is required.")
                .Length(3, 100).WithMessage("First name must be greatter then 3 chars and less thean 100 char");

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage("last name is required.")
                .Length(3, 100).WithMessage("last name must be greatter then 3 chars and less thean 100 char"); ;
        }
    }
}
