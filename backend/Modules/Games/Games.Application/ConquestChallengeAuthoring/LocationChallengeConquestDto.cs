namespace Games.Application.ConquestChallengeAuthoring;

// NeighbourhoodName is null when the start location is outside every neighbourhood.
public sealed record LocationChallengeConquestDto(bool IsForConquest, string? NeighbourhoodName);
