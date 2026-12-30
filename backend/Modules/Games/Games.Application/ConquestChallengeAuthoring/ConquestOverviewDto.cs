namespace Games.Application.ConquestChallengeAuthoring;

// Neighbourhoods holds all of them, also those without a challenge. The other two lists hold the challenges
// outside every neighbourhood.
public sealed record ConquestOverviewDto(
    List<ConquestNeighbourhoodDto> Neighbourhoods,
    List<ConquestQuizDto> QuizzesOutsideNeighbourhoods,
    List<ConquestLocationChallengeDto> LocationChallengesOutsideNeighbourhoods);
