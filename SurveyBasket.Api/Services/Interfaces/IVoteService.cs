using SurveyBasket.Api.Contracts.Votes;

namespace SurveyBasket.Api.Services.Interfaces
{
    public interface IVoteService
    {
        Task<Result<bool>> AddVoteAsync(int PollId, string UserId, VoteRequest request
            , CancellationToken cancellationToken = default);
    }
}
