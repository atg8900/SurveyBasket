

namespace SurveyBasket.Api.Errors
{
    public record UserErrors
    {
        public static readonly Error InvalidCredentials =
            new("User.InvalidCredentials", "Invalid email/password", StatusCodes.Status400BadRequest);
        public static readonly Error LockedUser =
        new("User.LockedUser", "Locked user, please contact your administrator", StatusCodes.Status401Unauthorized);
        public static readonly Error DisabledUser =
        new("User.DisabledUser", "Disabled user, please contact your administrator", StatusCodes.Status401Unauthorized);

        public static readonly Error InvalidRoles =
        new("Role.InvalidRoles", "Invalid roles", StatusCodes.Status400BadRequest);
        public static readonly Error InvalidJwtToken =
            new("User.InvalidJwtToken", "Invalid Jwt token", StatusCodes.Status400BadRequest);

        public static readonly Error InvalidRefreshToken =
            new("User.InvalidRefreshToken", "Invalid refresh token", StatusCodes.Status400BadRequest);
        public static readonly Error DuplicatedEmail =
            new("User.DuplicatedEmail", "there are already a signed in user", StatusCodes.Status409Conflict);
        public static readonly Error EmailNotConfirmed =
            new("User.EmailNotConfirmed", "please confirm your email befor trying to signin", StatusCodes.Status401Unauthorized);
        public static readonly Error InvalidCode =
            new("User.InvalidCode", "Invalid verification Code", StatusCodes.Status401Unauthorized);
        public static readonly Error UserNotFound =
   new("User.UserNotFound", "User is not found", StatusCodes.Status404NotFound);
        public static readonly Error DuplicatedConfirmation =
            new("User.DuplicatedConfirmation", "your email is already confirmed", StatusCodes.Status400BadRequest);


    }
}
