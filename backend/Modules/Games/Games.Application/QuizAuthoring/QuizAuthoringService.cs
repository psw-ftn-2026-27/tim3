using Games.Application.Quizzes;
using Games.Application.ThematicChallenges;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.QuizAuthoring;

public sealed class QuizAuthoringService
{
    private readonly IQuizRepository _quizRepository;
    private readonly ThematicChallengeChainGuard _chainGuard;
    private readonly IUnitOfWork _unitOfWork;

    public QuizAuthoringService(
        IQuizRepository quizRepository,
        ThematicChallengeChainGuard chainGuard,
        IUnitOfWork unitOfWork)
    {
        _quizRepository = quizRepository;
        _chainGuard = chainGuard;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(Guid authorId, CreateQuizDto dto)
    {
        await _chainGuard.EnsureEditableAsync(dto.ThematicChallengeId);
        var details = new QuizDetails(dto.Title, dto.Description, dto.ExperiencePoints);
        var quiz = new Quiz(authorId, details, dto.ThematicChallengeId);

        _quizRepository.Add(quiz);
        await _unitOfWork.SaveChangesAsync();

        return quiz.Id;
    }

    public async Task UpdateDetailsAsync(Guid quizId, UpdateQuizDetailsDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureEditableAsync(quiz.ThematicChallengeId);

        var location = dto.Location is null ? null : new Location(dto.Location.Latitude, dto.Location.Longitude);
        quiz.UpdateDetails(new QuizDetails(dto.Title, dto.Description, dto.ExperiencePoints), location);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AddQuestionAsync(Guid quizId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureEditableAsync(quiz.ThematicChallengeId);

        quiz.AddQuestion(dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateQuestionAsync(Guid quizId, Guid questionId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureEditableAsync(quiz.ThematicChallengeId);

        quiz.UpdateQuestion(questionId, dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveQuestionAsync(Guid quizId, Guid questionId)
    {
        var quiz = await GetQuizAsync(quizId);
        await _chainGuard.EnsureEditableAsync(quiz.ThematicChallengeId);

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
