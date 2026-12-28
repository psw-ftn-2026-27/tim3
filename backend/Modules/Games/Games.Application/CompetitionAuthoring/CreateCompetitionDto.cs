using Games.Domain.Competitions;

namespace Games.Application.CompetitionAuthoring;

public sealed record CreateCompetitionDto(
    string Name,
    string Description,
    CompetitionType Type,
    int ExperienceGained,
    double? GatheringLatitude,
    double? GatheringLongitude,
    int MaxParticipants,
    int? MaxTeamSize,
    int MaxDurationInMinutes);
