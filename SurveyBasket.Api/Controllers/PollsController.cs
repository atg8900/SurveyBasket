using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;



namespace SurveyBasket.Api.Controllers
{
    [ApiVersion(1, Deprecated = true)]
    [ApiVersion(2)]
    [Route("api/[controller]")]
    [ApiController]
    public class PollsController(IPollService pollService) : ControllerBase
    {
        private readonly IPollService _pollService = pollService;

        [HttpGet("getAll")]
        [HasPermission(Permissions.GetPolls)]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken = default)
        {
            return Ok(await _pollService.GetAllAsync(cancellationToken));
        }

        [MapToApiVersion(1)]
        [HttpGet("current")]
        [Authorize(Roles = DefaultRoles.Member)]
        [EnableRateLimiting(RateLimiters.UserLimiter)]
        public async Task<IActionResult> GetCurrentV1(CancellationToken cancellationToken)
        {
            return Ok(await _pollService.GetCurrentAsyncV1(cancellationToken));
        }

        [MapToApiVersion(2)]
        [HttpGet("current")]
        [Authorize(Roles = DefaultRoles.Member)]
        [EnableRateLimiting(RateLimiters.UserLimiter)]
        public async Task<IActionResult> GetCurrentV2(CancellationToken cancellationToken)
        {
            return Ok(await _pollService.GetCurrentAsyncV2(cancellationToken));
        }

        [HttpGet("{id}")]
        [HasPermission(Permissions.GetPolls)]
        public async Task<IActionResult> Get([FromRoute] int id, CancellationToken cancellationToken = default)
        {
            var poll = await _pollService.GetByIdAsync(id, cancellationToken);
            if (poll.IsFailur)
                return Problem(statusCode: StatusCodes.Status404NotFound, title: poll.Error.Code, detail: poll.Error.Description);

            var response = poll.Value.Adapt<PollResponse>();

            return Ok(response);
        }

        [HttpPost("")]
        [HasPermission(Permissions.AddPolls)]
        public async Task<IActionResult> Add([FromBody] CreatePollRequest request, CancellationToken cancellationToken)
        {
            var result = await _pollService.AddAsync(request, cancellationToken);

            return result.IsSuccess
                ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
                : result.ToProblem();
        }

        [HttpPut("{id}")]
        [HasPermission(Permissions.UpdatePolls)]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] CreatePollRequest request,
            CancellationToken cancellationToken)
        {
            var result = await _pollService.UpdateAsync(id, request, cancellationToken);

            if (result.IsSuccess)
                return NoContent();

            return result.Error.Equals(PollErrors.DuplicatedPollTitle)
                    ? result.ToProblem()
                    : result.ToProblem();
        }
        [HttpDelete("{id}")]
        [HasPermission(Permissions.DeletePolls)]
        public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
        {
            var result = await _pollService.DeleteAsync(id, cancellationToken);
            return result.IsSuccess ? NoContent() : result.ToProblem();
        }

        [HttpPut("{id}/TogglePublish")]
        [HasPermission(Permissions.UpdatePolls)]
        public async Task<IActionResult> TogglePublish([FromRoute] int id, CancellationToken cancellationToken)
        {
            var result = await _pollService.TogglePublishStatusAsync(id, cancellationToken);
            return result.IsSuccess ? NoContent() : result.ToProblem();
        }


    }
}
