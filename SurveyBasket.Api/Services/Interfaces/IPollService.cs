namespace SurveyBasket.Api.Services.Interfaces
{
    public interface IPollService
    {
        Task<IEnumerable<PollResponse>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<Result<IEnumerable<PollResponse>>> GetCurrentAsyncV1(CancellationToken cancellationToken = default);
        Task<Result<IEnumerable<PollResponseV2>>> GetCurrentAsyncV2(CancellationToken cancellationToken = default);
        Task<Result<PollResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Result<PollResponse>> AddAsync(CreatePollRequest poll, CancellationToken cancellationToken = default);
        Task<Result> UpdateAsync(int id, CreatePollRequest poll, CancellationToken cancellationToken);

        Task<Result> DeleteAsync(int id, CancellationToken cancellationToken);
        Task<Result> TogglePublishStatusAsync(int id, CancellationToken cancellationToken = default);

    }
}
