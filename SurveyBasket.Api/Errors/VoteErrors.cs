namespace SurveyBasket.Api.Errors
{
    public static class VoteErrors
    {
        public static readonly Error VoteNotFound =
            new("Vote.NotFound", "No Vote was found with the given ID", StatusCodes.Status404NotFound);
        public static readonly Error InvalidQuestions =
           new("Vote.InvalidQuestions", "Invalid Questions", StatusCodes.Status409Conflict);

        public static readonly Error DuplicatedVote =
           new("Vote.Duplicated", "This User had voted on this poll before", StatusCodes.Status409Conflict);
    }
}
