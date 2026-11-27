using SurveyBasket.Api.Contracts.Results;
using SurveyBasket.Api.Contracts.Votes;

namespace SurveyBasket.Api.Services.Interfaces
{
    public interface IResultService
    {
        Task<Result<PollVotesResponse>> GetPollVoteAsync(int PollId, CancellationToken cancellationToken = default);
        Task<Result<IEnumerable<VotesPerDayResponse>>> GetVotePerDayAsync(int PollId, CancellationToken cancellationToken = default);
        Task<Result<IEnumerable<VotePerQuestionResponse>>> GetVotePerQuestionAsync(int PollId, CancellationToken cancellationToken = default);
    }
}
