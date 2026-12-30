namespace Games.Application.ConquestChallengeAuthoring;

// HasLocation is false while the quiz has no location yet. NeighbourhoodName is null then, and also when the
// location is outside every neighbourhood.
public sealed record QuizConquestDto(bool IsForConquest, bool HasLocation, string? NeighbourhoodName);
