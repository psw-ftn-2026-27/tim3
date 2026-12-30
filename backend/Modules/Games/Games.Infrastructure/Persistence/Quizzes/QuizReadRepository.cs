using Games.Application.Chains;
using Games.Application.CompetitionAuthoring;
using Games.Application.ConquestChallengeAuthoring;
using Games.Application.QuizAuthoring;
using Games.Application.QuizPlaying;
using Games.Application.Quizzes;
using Games.Application.ThematicChallengeAuthoring;
using Games.Application.ThematicChallenges;
using Games.Domain.Chains;
using Games.Domain.Quizzes;
using Microsoft.EntityFrameworkCore;
using Shared.Domain;

namespace Games.Infrastructure.Persistence.Quizzes;

internal sealed class QuizReadRepository : IQuizReadRepository
{
    private readonly GamesDbContext _dbContext;

    public QuizReadRepository(GamesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<QuizDto?> GetByIdAsync(Guid id)
    {
        return ProjectToDtos(_dbContext.Quizzes.Where(quiz => quiz.Id == id)).FirstOrDefaultAsync();
    }

    public async Task<PageResult<QuizDto>> GetAllAsync(int page, int pageSize)
    {
        var quizzes = _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership == null)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id);

        var totalCount = await quizzes.CountAsync();
        var items = await ProjectToDtos(quizzes)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<QuizDto>(items, totalCount);
    }

    public async Task<PageResult<PublishedQuizDto>> GetPublishedAsync(Guid explorerId, int page, int pageSize)
    {
        var quizzes = _dbContext.Quizzes
            .Where(quiz => quiz.Status == QuizStatus.Published && quiz.Location != null
                && quiz.ChainMembership == null)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id);

        var totalCount = await quizzes.CountAsync();
        var items = await quizzes
            .Select(quiz => new PublishedQuizDto(
                quiz.Id,
                quiz.Details.Title,
                quiz.Details.Description,
                quiz.Details.ExperiencePoints,
                new LocationDto(quiz.Location!.Latitude, quiz.Location.Longitude),
                quiz.Questions.Count,
                _dbContext.QuizParticipations.Any(participation =>
                    participation.QuizId == quiz.Id
                    && participation.ExplorerId == explorerId
                    && participation.SolvedAt != null),
                _dbContext.QuizParticipations
                    .Where(participation => participation.QuizId == quiz.Id && participation.ExplorerId == explorerId)
                    .Select(participation => participation.Answers.Count(answer => answer.IsCorrect))
                    .FirstOrDefault()))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<PublishedQuizDto>(items, totalCount);
    }

    public Task<List<ChainChallengeDto>> GetByThematicChallengeAsync(Guid thematicChallengeId)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership!.Kind == ChainKind.ThematicChallenge
                && quiz.ChainMembership.ChainId == thematicChallengeId)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id)
            .Select(quiz => new ChainChallengeDto(quiz.Id, ChainChallengeType.Quiz, quiz.Details.Title, quiz.Details.ExperiencePoints))
            .ToListAsync();
    }

    public Task<List<CompetitionChallengeDto>> GetByCompetitionAsync(Guid competitionId)
    {
        return _dbContext.Quizzes
            .Where(quiz => quiz.ChainMembership!.Kind == ChainKind.Competition
                && quiz.ChainMembership.ChainId == competitionId)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id)
            .Select(quiz => new CompetitionChallengeDto(quiz.Id, ChainChallengeType.Quiz, quiz.Details.Title,
                quiz.Location == null ? null : quiz.Location.Latitude,
                quiz.Location == null ? null : quiz.Location.Longitude))
            .ToListAsync();
    }

    public Task<LocatedQuizDto?> GetLocatedAsync(Guid id)
    {
        return ProjectToLocated(_dbContext.Quizzes.Where(quiz => quiz.Id == id)).FirstOrDefaultAsync();
    }

    public Task<List<LocatedQuizDto>> GetForConquestAsync()
    {
        var quizzes = _dbContext.Quizzes
            .Where(quiz => quiz.IsForConquest)
            .OrderBy(quiz => quiz.Details.Title)
            .ThenBy(quiz => quiz.Id);

        return ProjectToLocated(quizzes).ToListAsync();
    }

    private static IQueryable<LocatedQuizDto> ProjectToLocated(IQueryable<Quiz> quizzes)
    {
        return quizzes
            .Select(quiz => new LocatedQuizDto(
                quiz.Id,
                quiz.Details.Title,
                quiz.Status,
                quiz.IsForConquest,
                quiz.Location == null ? null : new LocationDto(quiz.Location.Latitude, quiz.Location.Longitude)));
    }

    private static IQueryable<QuizDto> ProjectToDtos(IQueryable<Quiz> quizzes)
    {
        return quizzes
            .Select(quiz => new QuizDto(
                quiz.Id,
                quiz.AuthorId,
                quiz.Details.Title,
                quiz.Details.Description,
                quiz.Details.ExperiencePoints,
                quiz.Status,
                quiz.Location == null ? null : new LocationDto(quiz.Location.Latitude, quiz.Location.Longitude),
                quiz.Questions
                    .Select(question => new QuestionDto(
                        question.Id,
                        question.Text,
                        question.Answers
                            .Select(answer => new AnswerDto(answer.Text, answer.IsCorrect))
                            .ToList()))
                    .ToList(),
                quiz.ChainMembership == null
                    ? null
                    : new ChainMembershipDto(quiz.ChainMembership.Kind, quiz.ChainMembership.ChainId)));
    }
}
