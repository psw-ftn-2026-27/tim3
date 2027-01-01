using Games.Application.Quizzes;

namespace Games.Application.ConquestChallengeAuthoring;

// What the queries need to find the neighbourhood of a location challenge.
public sealed record LocatedLocationChallengeDto(Guid Id, string Name, bool IsForConquest, LocationDto StartLocation);
