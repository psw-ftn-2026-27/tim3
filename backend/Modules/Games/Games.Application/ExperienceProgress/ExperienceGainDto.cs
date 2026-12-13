using Games.Domain.ExplorerExperiences;

namespace Games.Application.ExperienceProgress;

public sealed record ExperienceGainDto(ExperienceSource Source, int Experience, DateTime GainedAt);
