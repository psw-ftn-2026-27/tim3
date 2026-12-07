using AutoMapper;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.SocialChallengeAuthoring;

public sealed class SocialChallengeAuthoringService
{
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SocialChallengeAuthoringService(
        ISocialChallengeRepository socialChallengeRepository,
        IThematicChallengeRepository thematicChallengeRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _socialChallengeRepository = socialChallengeRepository;
        _thematicChallengeRepository = thematicChallengeRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<SocialChallengeDto> CreateAsync(CreateSocialChallengeDto dto)
    {
        await EnsureChainEditableAsync(dto.ThematicChallengeId);
        var activePeriod = new ActivePeriod(dto.ActivePeriodStart, dto.ActivePeriodEnd);
        var location = Location.FromOptionalCoordinates(dto.Latitude, dto.Longitude);
        var socialChallenge = new SocialChallenge(dto.Name, activePeriod,
            dto.PeopleRequired, dto.GatheringRadius, dto.ExperienceGained, dto.EndMessage, location,
            dto.ThematicChallengeId);

        _socialChallengeRepository.Add(socialChallenge);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<SocialChallengeDto>(socialChallenge);
    }

    public async Task UpdateAsync(Guid socialChallengeId, UpdateSocialChallengeDto dto)
    {
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        await EnsureChainEditableAsync(socialChallenge.ThematicChallengeId);

        var activePeriod = new ActivePeriod(dto.ActivePeriodStart, dto.ActivePeriodEnd);
        var location = Location.FromOptionalCoordinates(dto.Latitude, dto.Longitude);
        socialChallenge.Update(dto.Name, activePeriod,
            dto.PeopleRequired, dto.GatheringRadius, dto.ExperienceGained, dto.EndMessage, location);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<SocialChallenge> GetSocialChallengeAsync(Guid socialChallengeId)
    {
        var socialChallenge = await _socialChallengeRepository.GetByIdAsync(socialChallengeId);
        if (socialChallenge is null)
        {
            throw new NotFoundException($"Social challenge {socialChallengeId} does not exist.");
        }
        return socialChallenge;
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
}
