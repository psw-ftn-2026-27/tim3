using Games.Application.Competitions;
using Games.Application.Lobbies;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Domain.Competitions;
using Games.Domain.Lobbies;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionLifecycle;

public sealed class CompetitionLifecycleService
{
    private readonly ICompetitionRepository _competitionRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly ILobbyRepository _lobbyRepository;
    private readonly CompetitionPublishing _competitionPublishing;
    private readonly CompetitionGathering _competitionGathering;
    private readonly IUnitOfWork _unitOfWork;

    public CompetitionLifecycleService(
        ICompetitionRepository competitionRepository,
        IQuizRepository quizRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ILocationChallengeRepository locationChallengeRepository,
        ILobbyRepository lobbyRepository,
        CompetitionPublishing competitionPublishing,
        CompetitionGathering competitionGathering,
        IUnitOfWork unitOfWork)
    {
        _competitionRepository = competitionRepository;
        _quizRepository = quizRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _locationChallengeRepository = locationChallengeRepository;
        _lobbyRepository = lobbyRepository;
        _competitionPublishing = competitionPublishing;
        _competitionGathering = competitionGathering;
        _unitOfWork = unitOfWork;
    }

    // The competition and every challenge in its chain are published in one save, or none of them is.
    public async Task PublishAsync(Guid competitionId)
    {
        var competition = await GetCompetitionAsync(competitionId);
        var quizzes = await _quizRepository.GetByCompetitionAsync(competitionId);
        var socialChallenges = await _socialChallengeRepository.GetByCompetitionAsync(competitionId);
        var locationChallenges = await _locationChallengeRepository.GetByCompetitionAsync(competitionId);

        _competitionPublishing.Publish(competition, quizzes, socialChallenges, locationChallenges);
        await _unitOfWork.SaveChangesAsync();
    }

    // Retiring, reactivating and archiving leave the chain as it is, because the status of the competition alone
    // decides whether it is on offer. Retiring also closes a lobby whose game has not begun.
    public async Task RetireAsync(Guid competitionId)
    {
        var competition = await GetCompetitionAsync(competitionId);
        var latestLobby = await _lobbyRepository.GetLatestOfCompetitionAsync(competitionId);

        _competitionGathering.Retire(competition, latestLobby, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ReactivateAsync(Guid competitionId)
    {
        var competition = await GetCompetitionAsync(competitionId);

        competition.Reactivate();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task ArchiveAsync(Guid competitionId)
    {
        var competition = await GetCompetitionAsync(competitionId);

        competition.Archive();
        await _unitOfWork.SaveChangesAsync();
    }

    // Deleting a competition deletes every challenge in its chain, all in one save.
    public async Task DeleteAsync(Guid competitionId)
    {
        var competition = await GetCompetitionAsync(competitionId);

        competition.EnsureDeletable();
        await RemoveChainAsync(competitionId);
        _competitionRepository.Remove(competition);
        await _unitOfWork.SaveChangesAsync();
    }

    // The chain is made of three aggregates, so each one's repository removes its own part.
    private async Task RemoveChainAsync(Guid competitionId)
    {
        foreach (var quiz in await _quizRepository.GetByCompetitionAsync(competitionId))
        {
            _quizRepository.Remove(quiz);
        }
        foreach (var socialChallenge in await _socialChallengeRepository.GetByCompetitionAsync(competitionId))
        {
            _socialChallengeRepository.Remove(socialChallenge);
        }
        foreach (var locationChallenge in await _locationChallengeRepository.GetByCompetitionAsync(competitionId))
        {
            _locationChallengeRepository.Remove(locationChallenge);
        }
    }

    private async Task<Competition> GetCompetitionAsync(Guid competitionId)
    {
        var competition = await _competitionRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }
        return competition;
    }
}
