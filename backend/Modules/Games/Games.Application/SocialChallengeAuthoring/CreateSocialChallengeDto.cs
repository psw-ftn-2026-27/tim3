namespace Games.Application.SocialChallengeAuthoring;

public sealed record CreateSocialChallengeDto(
    string Name,
    TimeOnly ActivePeriodStart,
    TimeOnly ActivePeriodEnd,
    int PeopleRequired,
    double GatheringRadius,
    int ExperienceGained,
    string EndMessage,
    double? Latitude,
    double? Longitude,
    Guid? ThematicChallengeId = null);
