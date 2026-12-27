using Games.Application.Chains;
using Games.Application.Quizzes;
using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.QuizAuthoring;

public sealed class QuizAuthoringService
{
    private readonly IQuizRepository _quizRepository;
    private readonly ChallengeChainGuard _chainGuard;
    private readonly IUnitOfWork _unitOfWork;

    public QuizAuthoringService(
        IQuizRepository quizRepository,
        ChallengeChainGuard chainGuard,
        IUnitOfWork unitOfWork)
    {
        _quizRepository = quizRepository;
        _chainGuard = chainGuard;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(Guid authorId, CreateQuizDto dto)
    {
        var membership = dto.ChainMembership is null ? null : new ChainMembership(dto.ChainMembership.Kind, dto.ChainMembership.ChainId);
        await _chainGuard.EnsureAcceptsIndividualChallengeAsync(membership);
        var details = new QuizDetails(dto.Title, dto.Description, dto.ExperiencePoints);
        var quiz = new Quiz(authorId, details, membership);

        _quizRepository.Add(quiz);
        await _unitOfWork.SaveChangesAsync();

        return quiz.Id;
    }

    public async Task UpdateDetailsAsync(Guid quizId, UpdateQuizDetailsDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureAcceptsIndividualChallengeAsync(quiz.ChainMembership);

        var location = dto.Location is null ? null : new Location(dto.Location.Latitude, dto.Location.Longitude);
        quiz.UpdateDetails(new QuizDetails(dto.Title, dto.Description, dto.ExperiencePoints), location);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AddQuestionAsync(Guid quizId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureAcceptsIndividualChallengeAsync(quiz.ChainMembership);

        quiz.AddQuestion(dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateQuestionAsync(Guid quizId, Guid questionId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureAcceptsIndividualChallengeAsync(quiz.ChainMembership);

        quiz.UpdateQuestion(questionId, dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveQuestionAsync(Guid quizId, Guid questionId)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureAcceptsIndividualChallengeAsync(quiz.ChainMembership);

        quiz.RemoveQuestion(questionId);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException($"Quiz {quizId} does not exist.");
        }
        return quiz;
    }

    private static List<Answer> ToAnswers(List<AnswerDto> dtos)
    {
        return dtos.Select(dto => new Answer(dto.Text, dto.IsCorrect)).ToList();
    }
}
