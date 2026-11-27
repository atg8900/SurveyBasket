using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using SurveyBasket.Api.Contracts.Votes;
using SurveyBasket.Api.Extensions;

namespace SurveyBasket.Api.Controllers
{
    [Route("api/polls/{pollId}/vote")]
    [ApiController]
    [Authorize(Roles = DefaultRoles.Member)]
    [EnableRateLimiting(RateLimiters.Concurrency)]
    public class VotesController(IQuestionService questionService, IVoteService voteService) : ControllerBase
    {
        private readonly IQuestionService _questionService = questionService;
        private readonly IVoteService _voteService = voteService;

        [HttpGet("")]

        public async Task<IActionResult> Start([FromRoute] int pollId, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();

            var result = await _questionService.GetAvailableAsync(pollId, userId!, cancellationToken);

            if (result.IsSuccess)
                return Ok(result.Value);

            return result.Error.Equals(VoteErrors.DuplicatedVote)
                ? result.ToProblem()
                : result.ToProblem();
        }

        [HttpPost("")]
        public async Task<IActionResult> Vote([FromRoute] int PollId, [FromBody] VoteRequest request, CancellationToken cancellationToken)
        {
            var UserId = User.GetUserId();
            var result = await _voteService.AddVoteAsync(PollId, UserId!, request, cancellationToken);




            return result.IsSuccess ? Created() : result.ToProblem();
        }
    }
}
