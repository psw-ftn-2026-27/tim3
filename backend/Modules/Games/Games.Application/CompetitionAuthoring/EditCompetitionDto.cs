namespace Games.Application.CompetitionAuthoring;

public sealed record EditCompetitionDto(
    string Name,
    string Description,
    int ExperienceGained,
    double? GatheringLatitude,
    double? GatheringLongitude,
    int MaxParticipants,
    int? MaxTeamSize,
    int MaxDurationInMinutes);
