using Games.Application.Competitions;
using Games.Application.SocialChallenges;
using Games.Domain.Competitions;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Games.Application.CompetitionAuthoring;

public sealed class CompetitionAuthoringService
{
    private readonly ICompetitionRepository _competitionRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompetitionAuthoringService(
        ICompetitionRepository competitionRepository,
        ISocialChallengeRepository socialChallengeRepository,
        IUnitOfWork unitOfWork)
    {
        _competitionRepository = competitionRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreateCompetitionDto dto)
    {
        var details = new CompetitionDetails(dto.Name, dto.Description, dto.ExperienceGained);
        var gatheringLocation = Location.FromOptionalCoordinates(dto.GatheringLatitude, dto.GatheringLongitude);
        var limits = new ParticipantLimits(dto.MaxParticipants, dto.MaxTeamSize);
        var competition = new Competition(details, dto.Type, gatheringLocation, limits,
            TimeSpan.FromMinutes(dto.MaxDurationInMinutes));

        _competitionRepository.Add(competition);
        await _unitOfWork.SaveChangesAsync();

        return competition.Id;
    }

    public async Task EditAsync(Guid competitionId, EditCompetitionDto dto)
    {
        var competition = await _competitionRepository.GetByIdAsync(competitionId);
        if (competition is null)
        {
            throw new NotFoundException($"Competition {competitionId} does not exist.");
        }
        var socialChallenges = await _socialChallengeRepository.GetByCompetitionAsync(competitionId);
        var largestPeopleRequired = socialChallenges
            .Select(socialChallenge => socialChallenge.Gathering.PeopleRequired)
            .DefaultIfEmpty(0)
            .Max();

        var details = new CompetitionDetails(dto.Name, dto.Description, dto.ExperienceGained);
        var gatheringLocation = Location.FromOptionalCoordinates(dto.GatheringLatitude, dto.GatheringLongitude);
        var limits = new ParticipantLimits(dto.MaxParticipants, dto.MaxTeamSize);
        competition.Edit(details, gatheringLocation, limits,
            TimeSpan.FromMinutes(dto.MaxDurationInMinutes), largestPeopleRequired);
        await _unitOfWork.SaveChangesAsync();
    }
}
