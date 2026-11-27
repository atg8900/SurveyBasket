using Hangfire;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using SurveyBasket.Api.Authentication;
using SurveyBasket.Api.Helpers;
using System.Security.Cryptography;
using System.Text;

namespace SurveyBasket.Api.Services.Implemnetations
{
    public class AuthService
        (
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtProvider jwt,
        IEmailSender emailSender,
        ApplicationDbContext dbContext,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuthService> logger) : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
        private readonly IJwtProvider _jwtProvider = jwt;
        private readonly IEmailSender _emailSender = emailSender;
        private readonly ApplicationDbContext _context = dbContext;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<AuthService> _logger = logger;
        private readonly int _RefreshTokenExpiryDays = 14;

        public async Task<Result<AuthenResponse>> GetTokenAsync(string Email, string Password, CancellationToken cancellationToken = default)
        {
            var User = await _userManager.FindByEmailAsync(Email);

            if (User is null)
                return Result.Failure<AuthenResponse>(UserErrors.InvalidCredentials);

            if (User.IsDisabled)
                return Result.Failure<AuthenResponse>(UserErrors.DisabledUser);

            var result = await _signInManager.PasswordSignInAsync(User, Password, false, true);
            if (result.Succeeded)
            {
                var (userRoles, userPermissions) = await GetUserRolesAndPermissions(User, cancellationToken);

                var (Token, ExpiresIn) = _jwtProvider.GenerateToken(User, userRoles, userPermissions);

                var RefreshToken = GenerateRefreshToken();
                var RefreshTokenExpiryDate = DateTime.UtcNow.AddDays(_RefreshTokenExpiryDays);

                User.RefreshTokens.Add(new RefreshToken
                {
                    Token = RefreshToken,
                    ExpiresOn = RefreshTokenExpiryDate,
                });

                await _userManager.UpdateAsync(User);
                var response = new AuthenResponse(User.Id, User.Email, User.FirstName, User.LastName, Token, ExpiresIn,
                    RefreshToken, RefreshTokenExpiryDate);

                return Result.Success<AuthenResponse>(response);

            }
            var error = result.IsNotAllowed
            ? UserErrors.EmailNotConfirmed
            : result.IsLockedOut
            ? UserErrors.LockedUser
            : UserErrors.InvalidCredentials;

            return Result.Failure<AuthenResponse>(error);

        }

        public async Task<Result<AuthenResponse>> GetRefreshTokenAsync(string token, string refreshToken, CancellationToken cancellationToken = default)
        {
            var userId = _jwtProvider.ValidateToken(token);

            if (userId is null)
                return Result.Failure<AuthenResponse>(UserErrors.InvalidJwtToken);

            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return Result.Failure<AuthenResponse>(UserErrors.InvalidJwtToken);
            if (user.IsDisabled)
                return Result.Failure<AuthenResponse>(UserErrors.DisabledUser);

            if (user.LockoutEnd > DateTime.UtcNow)
                return Result.Failure<AuthenResponse>(UserErrors.LockedUser);

            var userRefreshToken = user.RefreshTokens.SingleOrDefault(x => x.Token == refreshToken && x.IsActivated);

            if (userRefreshToken is null)
                return Result.Failure<AuthenResponse>(UserErrors.InvalidRefreshToken);


            userRefreshToken.RevokedOn = DateTime.UtcNow;

            var (userRoles, userPermissions) = await GetUserRolesAndPermissions(user, cancellationToken);
            var (newToken, expiresIn) = _jwtProvider.GenerateToken(user, userRoles, userPermissions);
            var newRefreshToken = GenerateRefreshToken();
            var refreshTokenExpiration = DateTime.UtcNow.AddDays(_RefreshTokenExpiryDays);

            user.RefreshTokens.Add(new RefreshToken
            {
                Token = newRefreshToken,
                ExpiresOn = refreshTokenExpiration
            });

            await _userManager.UpdateAsync(user);

            var response = new AuthenResponse(user.Id, user.Email, user.FirstName, user.LastName, newToken, expiresIn, newRefreshToken, refreshTokenExpiration);

            return Result.Success(response);
        }

        public async Task<Result> RevokeRefreshTokenAsync(string Token, string Refreshtoken, CancellationToken cancellationToken = default)
        {
            var UserId = _jwtProvider.ValidateToken(Token);

            if (UserId is null)
                return Result.Failure(UserErrors.InvalidJwtToken);

            var User = await _userManager.FindByIdAsync(UserId);

            if (User is null)
                return Result.Failure(UserErrors.InvalidJwtToken);

            var UserRefreshToken = User.RefreshTokens
                .SingleOrDefault(x => x.Token == Refreshtoken && x.IsActivated);

            if (UserRefreshToken is null)
                return Result.Failure(UserErrors.InvalidRefreshToken);

            //revoke refresh token 
            UserRefreshToken.RevokedOn = DateTime.UtcNow;

            await _userManager.UpdateAsync(User);
            return Result.Success();
        }

        public async Task<Result> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
        {
            var UserIsExists = await _userManager.Users.AnyAsync(x => x.Email == request.Email, cancellationToken);

            if (UserIsExists)
                return Result.Failure<AuthenResponse>(UserErrors.DuplicatedEmail);


            var User = request.Adapt<ApplicationUser>();

            var result = await _userManager.CreateAsync(User, request.Password);

            if (result.Succeeded)
            {
                var code = await _userManager.GenerateEmailConfirmationTokenAsync(User);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                _logger.LogInformation("Verification code : {code}", code);
                await SendConfirmationEmailAsync(User, code);
                return Result.Success();
            }

            var error = result.Errors.FirstOrDefault();

            return Result.Failure<AuthenResponse>(new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));

        }

        public async Task<Result> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
        {
            var User = await _userManager.FindByIdAsync(request.UserId);

            if (User == null)
                return Result.Failure(UserErrors.InvalidCode);

            if (User.EmailConfirmed)
                return Result.Failure(UserErrors.DuplicatedConfirmation);

            var code = request.Code;
            try
            {
                code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            }
            catch (FormatException)
            {
                return Result.Failure(UserErrors.InvalidCode);
            }

            var result = await _userManager.ConfirmEmailAsync(User, code);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(User, DefaultRoles.Member);
                return Result.Success();
            }

            var error = result.Errors.FirstOrDefault();

            return Result.Failure(new Error(error!.Code, error.Description, StatusCodes.Status400BadRequest));

        }


        public async Task<Result> ResendConfirmationEmailAsync(ResendConfirmationEmailRequest request, CancellationToken cancellationToken)
        {

            if (await _userManager.FindByEmailAsync(request.Email) is not { } user)
                return Result.Success();

            if (user.EmailConfirmed)
                return Result.Failure(UserErrors.DuplicatedConfirmation);

            var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            _logger.LogInformation("verification code : {code}", code);

            await SendConfirmationEmailAsync(user, code);

            return Result.Success();
        }
        public async Task<Result> SendResetPasswordCodeAsync(string email, CancellationToken cancellationToken = default)
        {
            if (await _userManager.FindByEmailAsync(email) is not { } user)
                return Result.Success();

            if (!user.EmailConfirmed)
                return Result.Failure(UserErrors.EmailNotConfirmed with { StatusCode = StatusCodes.Status400BadRequest });


            var code = await _userManager.GeneratePasswordResetTokenAsync(user);
            code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

            _logger.LogInformation("Reset code: {code}", code);

            await SendResetPasswordEmail(user, code);

            return Result.Success();
        }


        public async Task<Result> ResetPasswordAsync(ResetPasswordRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user is null || !user.EmailConfirmed)
                return Result.Failure(UserErrors.InvalidCode);

            IdentityResult result;

            try
            {
                var code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Code));
                result = await _userManager.ResetPasswordAsync(user, code, request.NewPassword);
            }
            catch (FormatException)
            {
                result = IdentityResult.Failed(_userManager.ErrorDescriber.InvalidToken());
            }

            if (result.Succeeded)
                return Result.Success();

            var error = result.Errors.First();

            return Result.Failure(new Error(error.Code, error.Description, StatusCodes.Status401Unauthorized));
        }

        #region Helper Methods
        private static string GenerateRefreshToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        }

        private async Task SendConfirmationEmailAsync(ApplicationUser User, string code)
        {
            //we won't use origin as i can't send url with the headers 
            var origin = _httpContextAccessor.HttpContext?.Request.Headers.Host;

            _logger.LogInformation("url is {origin}", origin);
            var EmailBody = EmailBodyBuilder.GenerateEmailBody("EmailConfirmation",
                new Dictionary<string, string>
                {
                { "{{name}}",User.FirstName+" "+User.LastName},
                { "{{action_url}}",$"https://{origin}/Auth/Confirm-Email?userId={User.Id}&code={code}" }
            });


            BackgroundJob.Enqueue(() => _emailSender.SendEmailAsync(User.Email!, "✅ Survay basket : email verification ", EmailBody));

            await Task.CompletedTask;

        }

        private async Task SendResetPasswordEmail(ApplicationUser user, string code)
        {
            var origin = _httpContextAccessor.HttpContext?.Request.Headers.Origin;

            var emailBody = EmailBodyBuilder.GenerateEmailBody("ForgetPassword",
                templateModel: new Dictionary<string, string>
                {
                { "{{name}}", user.FirstName },
                { "{{action_url}}", $"{origin}/auth/forgetPassword?email={user.Email}&code={code}" }
                }
            );

            BackgroundJob.Enqueue(() => _emailSender.SendEmailAsync(user.Email!, "✅ Survey Basket: Change Password", emailBody));

            await Task.CompletedTask;
        }


        private async Task<(IEnumerable<string> roles, IEnumerable<string> permissions)> GetUserRolesAndPermissions(ApplicationUser user, CancellationToken cancellationToken)
        {
            var userRoles = await _userManager.GetRolesAsync(user);

            var userPermissions = await (from r in _context.Roles
                                         join p in _context.RoleClaims
                                         on r.Id equals p.RoleId
                                         where userRoles.Contains(r.Name!)
                                         select p.ClaimValue!)
                                         .Distinct()
                                         .ToListAsync(cancellationToken);

            return (userRoles, userPermissions);
        }

        #endregion


    }
}
