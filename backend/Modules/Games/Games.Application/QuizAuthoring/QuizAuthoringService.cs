using Games.Application.Quizzes;
using Games.Application.ThematicChallenges;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Shared.Domain.Exceptions;

namespace Games.Application.QuizAuthoring;

public sealed class QuizAuthoringService
{
    private readonly IQuizRepository _quizRepository;
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public QuizAuthoringService(
        IQuizRepository quizRepository,
        IThematicChallengeRepository thematicChallengeRepository,
        IUnitOfWork unitOfWork)
    {
        _quizRepository = quizRepository;
        _thematicChallengeRepository = thematicChallengeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(Guid authorId, CreateQuizDto dto)
    {
        await EnsureChainEditableAsync(dto.ThematicChallengeId);
        var quiz = new Quiz(authorId, dto.Title, dto.Description, dto.ExperiencePoints, dto.ThematicChallengeId);

        _quizRepository.Add(quiz);
        await _unitOfWork.SaveChangesAsync();

        return quiz.Id;
    }

    public async Task UpdateDetailsAsync(Guid quizId, UpdateQuizDetailsDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await EnsureChainEditableAsync(quiz.ThematicChallengeId);

        var location = dto.Location is null ? null : new Location(dto.Location.Latitude, dto.Location.Longitude);
        quiz.UpdateDetails(dto.Title, dto.Description, dto.ExperiencePoints, location);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AddQuestionAsync(Guid quizId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await EnsureChainEditableAsync(quiz.ThematicChallengeId);

        quiz.AddQuestion(dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task UpdateQuestionAsync(Guid quizId, Guid questionId, QuestionInputDto dto)
    {
        var quiz = await GetQuizAsync(quizId);
        await EnsureChainEditableAsync(quiz.ThematicChallengeId);

        quiz.UpdateQuestion(questionId, dto.Text, ToAnswers(dto.Answers));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveQuestionAsync(Guid quizId, Guid questionId)
    {
        var quiz = await GetQuizAsync(quizId);
        await EnsureChainEditableAsync(quiz.ThematicChallengeId);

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

    // A challenge in a thematic challenge's chain is added, changed and removed only while that chain may change.
    private async Task EnsureChainEditableAsync(Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return;
        }

        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId.Value);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }
        thematicChallenge.EnsureChainEditable();
    }

    private static List<Answer> ToAnswers(List<AnswerDto> dtos)
    {
        return dtos.Select(dto => new Answer(dto.Text, dto.IsCorrect)).ToList();
    }
}
