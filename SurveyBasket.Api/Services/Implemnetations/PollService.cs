
using Hangfire;
namespace SurveyBasket.Api.Services.Implemnetations
{
    public class PollService(ApplicationDbContext context, INotificationService notificationService) : IPollService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly INotificationService _notificationService = notificationService;

        public async Task<IEnumerable<PollResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Polls
                .AsNoTracking()
                .ProjectToType<PollResponse>()
                .ToListAsync();
        }

        public async Task<Result<IEnumerable<PollResponse>>> GetCurrentAsyncV1(CancellationToken cancellationToken = default)
        {
            var Polls = await _context.Polls
                .Where(
                p => p.IsPublished &&
                p.StartsAt <= DateOnly.FromDateTime(DateTime.UtcNow) &&
                p.EndsAt >= DateOnly.FromDateTime(DateTime.UtcNow))
                .AsNoTracking()
                .ProjectToType<PollResponse>()
                .ToListAsync(cancellationToken);

            return Polls is null
                ? Result.Failure<IEnumerable<PollResponse>>(PollErrors.PollNotFound)
                : Result.Success<IEnumerable<PollResponse>>(Polls);
        }
        public async Task<Result<IEnumerable<PollResponseV2>>> GetCurrentAsyncV2(CancellationToken cancellationToken = default)
        {
            var Polls = await _context.Polls
               .Where(
               p => p.IsPublished &&
               p.StartsAt <= DateOnly.FromDateTime(DateTime.UtcNow) &&
               p.EndsAt >= DateOnly.FromDateTime(DateTime.UtcNow))
               .AsNoTracking()
               .ProjectToType<PollResponseV2>()
               .ToListAsync(cancellationToken);

            return Polls is null
                ? Result.Failure<IEnumerable<PollResponseV2>>(PollErrors.PollNotFound)
                : Result.Success<IEnumerable<PollResponseV2>>(Polls);
        }

        public async Task<Result<PollResponse>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var poll = await _context.Polls.FindAsync(id, cancellationToken);

            return poll is not null ? Result.Success(poll.Adapt<PollResponse>()) : Result.Failure<PollResponse>(PollErrors.PollNotFound);
        }

        public async Task<Result<PollResponse>> AddAsync(CreatePollRequest request, CancellationToken cancellationToken = default)
        {

            var isExistingTitle = await _context.Polls.AnyAsync(x => x.Title == request.Title, cancellationToken: cancellationToken);

            if (isExistingTitle)
                return Result.Failure<PollResponse>(PollErrors.DuplicatedPollTitle);

            var poll = request.Adapt<Poll>();

            await _context.AddAsync(poll, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return Result.Success(poll.Adapt<PollResponse>());
        }

        public async Task<Result> UpdateAsync(int id, CreatePollRequest poll, CancellationToken cancellationToken = default)
        {
            var isExistingTitle = await _context.Polls.AnyAsync(x => x.Title == poll.Title && x.Id != id, cancellationToken: cancellationToken);

            if (isExistingTitle)
                return Result.Failure<PollResponse>(PollErrors.DuplicatedPollTitle);

            var currentPoll = await _context.Polls.FindAsync(id, cancellationToken);

            if (currentPoll is null)
                return Result.Failure(PollErrors.PollNotFound);

            currentPoll = poll.Adapt(currentPoll);

            await _context.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        public async Task<Result> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            var poll = await _context.Polls.FindAsync(id, cancellationToken);

            if (poll is null)
                return Result.Failure(PollErrors.PollNotFound);

            _context.Polls.Remove(poll);
            await _context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }

        public async Task<Result> TogglePublishStatusAsync(int id, CancellationToken cancellationToken)
        {
            var UpdatedPoll = await _context.Polls.FindAsync(id, cancellationToken);

            if (UpdatedPoll == null)
                return Result.Failure(PollErrors.PollNotFound);

            UpdatedPoll.IsPublished = !UpdatedPoll.IsPublished;
            await _context.SaveChangesAsync(cancellationToken);
            if (UpdatedPoll.IsPublished && UpdatedPoll.StartsAt == DateOnly.FromDateTime(DateTime.UtcNow))
                BackgroundJob.Enqueue(() => _notificationService.SendNewPollsNotification(UpdatedPoll.Id));

            return Result.Success();

        }

    }
}
