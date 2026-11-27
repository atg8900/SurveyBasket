
using Microsoft.Extensions.Caching.Hybrid;
using SurveyBasket.Api.Contracts.Answers;
using SurveyBasket.Api.Contracts.Common;
using SurveyBasket.Api.Contracts.Questions;
using System.Linq.Dynamic.Core;

namespace SurveyBasket.Api.Services.Implemnetations
{
    public class QuestionService(ApplicationDbContext context, HybridCache hybridCache) : IQuestionService
    {
        private readonly ApplicationDbContext _context = context;
        private readonly HybridCache _hybridCache = hybridCache;
        private const string _cachePrefix = "availableQuestions";


        public async Task<Result<PaginatedList<QuestionResponse>>> GetAllAsync(int pollId, RequestFilters filters, CancellationToken cancellationToken = default)
        {
            var pollIsExists = await _context.Polls.AnyAsync(x => x.Id == pollId, cancellationToken: cancellationToken);

            if (!pollIsExists)
                return Result.Failure<PaginatedList<QuestionResponse>>(PollErrors.PollNotFound);

            var query = _context.Questions
                .Where(x => x.PollId == pollId);

            if (!string.IsNullOrEmpty(filters.SearchValue))
            {
                query = query.Where(x => x.Content.Contains(filters.SearchValue));
            }

            if (!string.IsNullOrEmpty(filters.SortColumn))
            {
                query = query.OrderBy($"{filters.SortColumn} {filters.SortDirection}");
            }

            var source = query
                            .Include(x => x.Answers)
                            .ProjectToType<QuestionResponse>()
                            .AsNoTracking();

            var questions = await PaginatedList<QuestionResponse>.CreateAsync(source, filters.PageNumber, filters.PageSize, cancellationToken);

            return Result.Success(questions);
        }
        public async Task<Result<QuestionResponse>> GetByIdAsync(int PollId, int QuestionId, CancellationToken cancellationToken)
        {
            var ExistingPoll = await _context.Polls.AnyAsync(x => x.Id == PollId, cancellationToken);

            if (!ExistingPoll)
                return Result.Failure<QuestionResponse>(PollErrors.PollNotFound);

            var question = _context.Questions
                .Where(q => q.Id == QuestionId && q.PollId == PollId)
                .Include(q => q.Answers)
                .ProjectToType<QuestionResponse>()
                .AsNoTracking()
                .FirstOrDefault();

            if (question is null)
                return Result.Failure<QuestionResponse>(QuestionErrors.QuestionNotFound);

            return Result.Success(question)!;

        }

        public async Task<Result<QuestionResponse>> AddAsync(int PollId, QuestionRequest request, CancellationToken cancellationToken = default)
        {
            var PollIsExists = await _context.Polls.AnyAsync(x => x.Id == PollId, cancellationToken);

            if (!PollIsExists)
                return Result.Failure<QuestionResponse>(PollErrors.PollNotFound);

            var QuestionIsExists = await _context.Questions
                .AnyAsync(x => x.Content == request.Content && x.PollId == PollId, cancellationToken);

            if (QuestionIsExists)
                return Result.Failure<QuestionResponse>(QuestionErrors.DuplicatedQuestionContent);
            var question = request.Adapt<Question>();
            question.PollId = PollId;


            await _context.AddAsync(question, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await _hybridCache.RemoveAsync($"{_cachePrefix}-{PollId}", cancellationToken);
            return Result.Success(question.Adapt<QuestionResponse>());


        }


        public async Task<Result<bool>> ToggleStatusAsync(int PollId, int id, CancellationToken cancellationToken = default)
        {
            var question = await _context.Questions
                .SingleOrDefaultAsync(q => q.PollId == PollId && q.Id == id, cancellationToken);

            if (question == null)
                return Result.Failure<bool>(QuestionErrors.QuestionNotFound);


            question.IsActivated = !question.IsActivated;

            await _context.SaveChangesAsync(cancellationToken);
            await _hybridCache.RemoveAsync($"{_cachePrefix}-{PollId}", cancellationToken);

            return Result.Success(question.IsActivated);
        }

        public async Task<Result<QuestionResponse>> UpdateAsync(int PollId, int id, QuestionRequest request, CancellationToken cancellationToken = default)
        {
            var QuestionIsExists = await _context.Questions
                                  .AnyAsync(
                                  X => X.PollId == PollId
                                  && X.Id != id
                                  && X.Content == request.Content, cancellationToken);
            if (QuestionIsExists)
                return Result.Failure<QuestionResponse>(QuestionErrors.DuplicatedQuestionContent);
            var question = await _context.Questions
                                  .Include(x => x.Answers)
                                  .SingleOrDefaultAsync(
                                  X => X.PollId == PollId
                                  && X.Id == id, cancellationToken);
            if (question is null)
                return Result.Failure<QuestionResponse>(QuestionErrors.QuestionNotFound);
            question.Content = request.Content;

            //current answers 
            var currentAnswers = question.Answers.Select(x => x.Content).ToList();

            //add new answers
            var newAnswers = request.Answers.Except(currentAnswers).ToList();

            newAnswers.ForEach(ans =>
            {
                question.Answers.Add(new Answer { Content = ans });
            });
            //dis-activate the current answers 
            question.Answers.ToList().ForEach(ans =>
            {
                ans.IsActivated = request.Answers.Contains(ans.Content);
            });
            await _context.SaveChangesAsync(cancellationToken);
            var response = question.Adapt<QuestionResponse>() with
            {
                Answers = question.Answers
                                  .Where(x => x.IsActivated)
                                  .Adapt<IEnumerable<AnswerResponse>>()
            };
            await _hybridCache.RemoveAsync($"{_cachePrefix}-{PollId}", cancellationToken);

            return Result.Success(response);
        }


        public async Task<Result<IEnumerable<QuestionResponse>>> GetAvailableAsync(int pollId, string userId, CancellationToken cancellationToken = default)
        {
            var hasVote = await _context.Votes.AnyAsync(x => x.PollId == pollId && x.UserId == userId, cancellationToken);

            if (hasVote)
                return Result.Failure<IEnumerable<QuestionResponse>>(VoteErrors.DuplicatedVote);

            var pollIsExists = await _context.Polls.AnyAsync(x => x.Id == pollId && x.IsPublished && x.StartsAt <= DateOnly.FromDateTime(DateTime.UtcNow) && x.EndsAt >= DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken);

            if (!pollIsExists)
                return Result.Failure<IEnumerable<QuestionResponse>>(PollErrors.PollNotFound);

            var cacheKey = $"{_cachePrefix}-{pollId}";

            var questions = await _hybridCache.GetOrCreateAsync<IEnumerable<QuestionResponse>>(
                cacheKey,
                async cacheEntry => await _context.Questions
                    .Where(x => x.PollId == pollId && x.IsActivated)
                    .Include(x => x.Answers)
                    .Select(q => new QuestionResponse(
                        q.Id,
                        q.Content,
                        q.Answers.Where(a => a.IsActivated).Select(a => new AnswerResponse(a.Id, a.Content))
                    ))
                    .AsNoTracking()
                    .ToListAsync(cancellationToken)
            );

            return Result.Success(questions!);
        }
    }
}
