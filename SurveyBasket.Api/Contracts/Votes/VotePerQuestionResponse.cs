namespace SurveyBasket.Api.Contracts.Votes
{
    public record VotePerQuestionResponse(
     string Question,
     IEnumerable<VotesPerAnswerResponse> Answers
     );
}
