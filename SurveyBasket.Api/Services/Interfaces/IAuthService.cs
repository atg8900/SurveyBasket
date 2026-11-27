namespace SurveyBasket.Api.Services.Interfaces
{
    public interface IAuthService
    {
        Task<Result<AuthenResponse>> GetTokenAsync(string Email, string Password, CancellationToken cancellationToken = default);
        Task<Result<AuthenResponse>> GetRefreshTokenAsync(string Token, string Refreshtoken, CancellationToken cancellationToken = default);
        Task<Result> RevokeRefreshTokenAsync(string Token, string Refreshtoken, CancellationToken cancellationToken = default);
        Task<Result> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
        Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
        Task<Result> ResendConfirmationEmailAsync(ResendConfirmationEmailRequest request, CancellationToken cancellationToken = default);
        Task<Result> SendResetPasswordCodeAsync(string email, CancellationToken cancellationToken = default);
        Task<Result> ResetPasswordAsync(ResetPasswordRequest request);

    }
}
