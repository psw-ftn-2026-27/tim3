using Games.Application.ExplorerExperiences;
using Games.Application.QuizParticipations;
using Games.Application.Quizzes;
using Games.Application.Races;
using Games.Application.ThematicChallengeParticipations;
using Games.Domain.Locations;
using Games.Domain.QuizParticipations;
using Games.Domain.Quizzes;
using Maps.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.QuizPlaying;

public sealed class QuizPlayingService
{
    private readonly IQuizRepository _quizRepository;
    private readonly IQuizParticipationRepository _participationRepository;
    private readonly IMapsApi _mapsApi;
    private readonly QuizPlay _quizPlay;
    private readonly ExplorerExperienceLoader _explorerExperienceLoader;
    private readonly ThematicChallengeChainLoader _chainLoader;
    private readonly RaceLoader _raceLoader;
    private readonly RaceEndNotifier _raceEndNotifier;
    private readonly IUnitOfWork _unitOfWork;

    public QuizPlayingService(
        IQuizRepository quizRepository,
        IQuizParticipationRepository participationRepository,
        IMapsApi mapsApi,
        QuizPlay quizPlay,
        ExplorerExperienceLoader explorerExperienceLoader,
        ThematicChallengeChainLoader chainLoader,
        RaceLoader raceLoader,
        RaceEndNotifier raceEndNotifier,
        IUnitOfWork unitOfWork)
    {
        _quizRepository = quizRepository;
        _participationRepository = participationRepository;
        _mapsApi = mapsApi;
        _quizPlay = quizPlay;
        _explorerExperienceLoader = explorerExperienceLoader;
        _chainLoader = chainLoader;
        _raceLoader = raceLoader;
        _raceEndNotifier = raceEndNotifier;
        _unitOfWork = unitOfWork;
    }

    public async Task ActivateAsync(Guid quizId, Guid explorerId, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var quiz = await GetQuizAsync(quizId);
        var position = await _mapsApi.GetCurrentPositionAsync(explorerId)
            ?? throw new DomainException("Unable to access your location.");
        var existingParticipation = await _participationRepository.GetAsync(quizId, explorerId, lobbyId);
        var participation = existingParticipation ?? new QuizParticipation(quizId, explorerId, lobbyId);
        var chain = await _chainLoader.LoadAsync(explorerId, quiz.ChainMembership?.ThematicChallengeId);
        var race = await _raceLoader.LoadForActivationAsync(explorerId, lobbyId, now);

        _quizPlay.Activate(quiz, participation, chain, race,
            new Position(new Location(position.Latitude, position.Longitude), position.SetAt), now);
        if (existingParticipation is null)
        {
            _participationRepository.Add(participation);
        }
        await _chainLoader.StoreIfStartedAsync(chain);

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task SubmitAnswerAsync(Guid quizId, Guid explorerId, SubmitAnswerDto dto, Guid? lobbyId)
    {
        var now = DateTime.UtcNow;
        var quiz = await GetQuizAsync(quizId);
        var participation = await _participationRepository.GetAsync(quizId, explorerId, lobbyId)
            ?? throw new NotFoundException($"You have not started quiz {quizId}.");
        var explorerExperience = await _explorerExperienceLoader.LoadAsync(explorerId);
        var chain = await _chainLoader.LoadAsync(explorerId, quiz.ChainMembership?.ThematicChallengeId);
        var run = await _raceLoader.LoadRunAsync(explorerId, lobbyId, now);

        _quizPlay.Answer(quiz, participation, explorerExperience, chain, run, dto.QuestionId, dto.AnswerIndex, now);
        await _unitOfWork.SaveChangesAsync();

        await _raceEndNotifier.NotifyOthersIfClosedAsync(run?.Race, explorerId);
    }

    private async Task<Quiz> GetQuizAsync(Guid quizId)
    {
        var quiz = await _quizRepository.GetByIdAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException("This quiz is not available.");
        }
        return quiz;
    }
}
