using SurveyBasket.Api.Contracts.Common;
using SurveyBasket.Api.Contracts.Questions;

namespace SurveyBasket.Api.Services.Interfaces
{
    public interface IQuestionService
    {
        Task<Result<QuestionResponse>> GetByIdAsync(int PollId, int QuestionId, CancellationToken cancellationToken);

        Task<Result<PaginatedList<QuestionResponse>>> GetAllAsync(int pollId, RequestFilters filters, CancellationToken cancellationToken = default); Task<Result<QuestionResponse>> AddAsync(int PollId, QuestionRequest request, CancellationToken cancellationToken = default);

        Task<Result<QuestionResponse>> UpdateAsync(int PollId, int id, QuestionRequest request, CancellationToken cancellationToken = default);

        Task<Result<bool>> ToggleStatusAsync(int PollId, int id, CancellationToken cancellationToken = default);

        Task<Result<IEnumerable<QuestionResponse>>> GetAvailableAsync(int PollId, string UserId, CancellationToken cancellationToken);

    }
}
