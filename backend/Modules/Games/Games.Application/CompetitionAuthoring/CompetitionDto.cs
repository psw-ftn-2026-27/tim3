using Games.Domain.Competitions;

namespace Games.Application.CompetitionAuthoring;

public sealed record CompetitionDto(
    Guid Id,
    string Name,
    string Description,
    CompetitionType Type,
    CompetitionStatus Status,
    int ExperienceGained,
    double GatheringLatitude,
    double GatheringLongitude,
    int MaxParticipants,
    int? MaxTeamSize,
    int MaxDurationInMinutes,
    List<CompetitionChallengeDto> Chain);
