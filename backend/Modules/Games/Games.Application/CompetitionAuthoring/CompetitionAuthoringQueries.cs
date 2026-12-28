using Games.Application.Competitions;
using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionAuthoring;

public sealed class CompetitionAuthoringQueries
{
    private readonly ICompetitionReadRepository _competitionReadRepository;
    private readonly IQuizReadRepository _quizReadRepository;
    private readonly ISocialChallengeReadRepository _socialChallengeReadRepository;
    private readonly ILocationChallengeReadRepository _locationChallengeReadRepository;

    public CompetitionAuthoringQueries(
        ICompetitionReadRepository competitionReadRepository,
        IQuizReadRepository quizReadRepository,
        ISocialChallengeReadRepository socialChallengeReadRepository,
        ILocationChallengeReadRepository locationChallengeReadRepository)
    {
        _competitionReadRepository = competitionReadRepository;
        _quizReadRepository = quizReadRepository;
        _socialChallengeReadRepository = socialChallengeReadRepository;
        _locationChallengeReadRepository = locationChallengeReadRepository;
    }

    public Task<PageResult<CompetitionSummaryDto>> GetAllAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _competitionReadRepository.GetPageAsync(page, pageSize);
    }

    // The chain is made of three aggregates, so each one's read repository projects its own part
    // and the competition's data is completed with the whole chain here.
    public async Task<CompetitionDto> GetByIdAsync(Guid competitionId)
    {
        var competition = await _competitionReadRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }

        var quizzes = await _quizReadRepository.GetByCompetitionAsync(competitionId);
        var socialChallenges = await _socialChallengeReadRepository.GetByCompetitionAsync(competitionId);
        var locationChallenges = await _locationChallengeReadRepository.GetByCompetitionAsync(competitionId);

        return competition with { Chain = [.. quizzes, .. socialChallenges, .. locationChallenges] };
    }
}
