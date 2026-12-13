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
    private readonly ThematicChallengeChainGuard _chainGuard;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SocialChallengeAuthoringService(
        ISocialChallengeRepository socialChallengeRepository,
        ThematicChallengeChainGuard chainGuard,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _socialChallengeRepository = socialChallengeRepository;
        _chainGuard = chainGuard;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<SocialChallengeDto> CreateAsync(CreateSocialChallengeDto dto)
    {
        await _chainGuard.EnsureEditableAsync(dto.ThematicChallengeId);
        var activePeriod = new ActivePeriod(dto.ActivePeriodStart, dto.ActivePeriodEnd);
        var location = Location.FromOptionalCoordinates(dto.Latitude, dto.Longitude);
        var gathering = new Gathering(dto.PeopleRequired, dto.GatheringRadius);
        var completion = new Completion(dto.ExperienceGained, dto.EndMessage);
        var socialChallenge = new SocialChallenge(dto.Name, activePeriod, gathering, completion, location,
            dto.ThematicChallengeId);

        _socialChallengeRepository.Add(socialChallenge);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<SocialChallengeDto>(socialChallenge);
    }

    public async Task UpdateAsync(Guid socialChallengeId, UpdateSocialChallengeDto dto)
    {
        var socialChallenge = await GetSocialChallengeAsync(socialChallengeId);
        await _chainGuard.EnsureEditableAsync(socialChallenge.ThematicChallengeId);

        var activePeriod = new ActivePeriod(dto.ActivePeriodStart, dto.ActivePeriodEnd);
        var location = Location.FromOptionalCoordinates(dto.Latitude, dto.Longitude);
        var gathering = new Gathering(dto.PeopleRequired, dto.GatheringRadius);
        var completion = new Completion(dto.ExperienceGained, dto.EndMessage);
        socialChallenge.Update(dto.Name, activePeriod, gathering, completion, location);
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
}
