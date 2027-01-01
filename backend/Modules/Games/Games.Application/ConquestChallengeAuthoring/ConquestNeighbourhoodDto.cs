namespace Games.Application.ConquestChallengeAuthoring;

public sealed record ConquestNeighbourhoodDto(
    Guid Id,
    string Name,
    List<ConquestQuizDto> Quizzes,
    List<ConquestLocationChallengeDto> LocationChallenges);
