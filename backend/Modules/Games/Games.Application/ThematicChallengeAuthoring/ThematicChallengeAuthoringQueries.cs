using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallenges;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed class ThematicChallengeAuthoringQueries
{
    private readonly IThematicChallengeReadRepository _thematicChallengeReadRepository;
    private readonly IQuizReadRepository _quizReadRepository;
    private readonly ISocialChallengeReadRepository _socialChallengeReadRepository;
    private readonly ILocationChallengeReadRepository _locationChallengeReadRepository;

    public ThematicChallengeAuthoringQueries(
        IThematicChallengeReadRepository thematicChallengeReadRepository,
        IQuizReadRepository quizReadRepository,
        ISocialChallengeReadRepository socialChallengeReadRepository,
        ILocationChallengeReadRepository locationChallengeReadRepository)
    {
        _thematicChallengeReadRepository = thematicChallengeReadRepository;
        _quizReadRepository = quizReadRepository;
        _socialChallengeReadRepository = socialChallengeReadRepository;
        _locationChallengeReadRepository = locationChallengeReadRepository;
    }

    public Task<PageResult<ThematicChallengeSummaryDto>> GetAllAsync(ThematicChallengeFilterDto filter, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return _thematicChallengeReadRepository.GetPageAsync(filter.Kind, page, pageSize, DateTime.UtcNow);
    }

    public async Task<CurrentThematicChallengesDto> GetCurrentAsync()
    {
        var now = DateTime.UtcNow;

        var weekly = await _thematicChallengeReadRepository.GetCurrentAsync(ThematicChallengeKind.Weekly, now);
        var monthly = await _thematicChallengeReadRepository.GetCurrentAsync(ThematicChallengeKind.Monthly, now);

        return new CurrentThematicChallengesDto(weekly, monthly);
    }

    // The chain is made of three aggregates, so each one's read repository projects its own part
    // and the thematic challenge's data is completed with the whole chain here.
    public async Task<ThematicChallengeDto> GetByIdAsync(Guid thematicChallengeId)
    {
        var thematicChallenge = await _thematicChallengeReadRepository.GetByIdAsync(thematicChallengeId);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }

        var quizzes = await _quizReadRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var socialChallenges = await _socialChallengeReadRepository.GetByThematicChallengeAsync(thematicChallengeId);
        var locationChallenges = await _locationChallengeReadRepository.GetByThematicChallengeAsync(thematicChallengeId);

        return thematicChallenge with { Chain = [.. quizzes, .. socialChallenges, .. locationChallenges] };
    }
}
