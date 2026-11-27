namespace SurveyBasket.Api.Abstractions.Conts
{
    public static class RegexPatterns
    {
        public const string Password = "^(?=.*[0-9])(?=.*[!@#$%^&*()\\-_=+{};:,<.>/?])(?=.*[a-z])(?=.*[A-Z]).{8,}$";
    }
}
