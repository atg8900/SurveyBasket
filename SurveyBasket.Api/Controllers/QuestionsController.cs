using Microsoft.AspNetCore.Authorization;
using SurveyBasket.Api.Contracts.Common;
using SurveyBasket.Api.Contracts.Questions;

namespace SurveyBasket.Api.Controllers
{
    [Route("api/polls/{pollId}/[controller]")]
    [ApiController]
    [Authorize]
    public class QuestionsController(IQuestionService questionService) : ControllerBase
    {
        private readonly IQuestionService _questionService = questionService;

        [HttpGet("{id}")]
        [HasPermission(Permissions.GetQuestions)]
        public async Task<IActionResult> Get([FromRoute] int PollId, [FromRoute] int id, CancellationToken cancellationToken)
        {
            var result = await _questionService.GetByIdAsync(PollId, id, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : result.ToProblem();

        }

        [HttpGet("")]
        [HasPermission(Permissions.GetQuestions)]
        public async Task<IActionResult> GetAll([FromRoute] int pollId, [FromQuery] RequestFilters filters, CancellationToken cancellationToken)
        {
            var result = await _questionService.GetAllAsync(pollId, filters, cancellationToken);

            return result.IsSuccess ? Ok(result.Value) : result.ToProblem();
        }

        [HttpPost("")]
        [HasPermission(Permissions.AddQuestions)]
        public async Task<IActionResult> Add([FromRoute] int PollId, [FromBody] QuestionRequest request, CancellationToken cancellationToken)
        {
            var result = await _questionService.AddAsync(PollId, request, cancellationToken);

            if (result.IsSuccess)
                return CreatedAtAction(nameof(Get), new { PollId, result.Value.Id }, result.Value);

            return result.Error.Equals(QuestionErrors.DuplicatedQuestionContent)
            ? result.ToProblem()
            : result.ToProblem();
        }

        [HttpPut("{id}")]
        [HasPermission(Permissions.UpdateQuestions)]
        public async Task<IActionResult> Update([FromRoute] int pollId, [FromRoute] int id, QuestionRequest request, CancellationToken cancellationToken)
        {
            var result = await _questionService.UpdateAsync(pollId, id, request, cancellationToken);

            return result.IsSuccess
                ? Ok(result.Value)
                : result.ToProblem();
        }

        [HttpPut("{id}/ToggleStatus")]
        [HasPermission(Permissions.UpdateQuestions)]
        public async Task<IActionResult> ToggleStatus([FromRoute] int PollId, [FromRoute] int id, CancellationToken cancellationToken)
        {
            var result = await _questionService.ToggleStatusAsync(PollId, id, cancellationToken);

            return result.IsSuccess ? NoContent() : result.ToProblem();
        }


    }
}
