using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExperienceProgress;

// LobbyId is set only for a competition, for the link to its result.
public sealed record ExperienceGainDto(ExperienceSource Source, int Experience, DateTime GainedAt, Guid? LobbyId);
