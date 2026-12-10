namespace Games.Application.LocationChallengeSolving;

// ThematicChallengeId is set for a challenge from a chain, for the link back to its thematic challenge.
public sealed record LocationChallengeHuntDto(
    Guid Id,
    string Name,
    int ExperienceGained,
    LocationChallengeState State,
    SearchCircleDto? SearchCircle,
    List<HiddenPointClueDto> HiddenPoints,
    Guid? ThematicChallengeId);
