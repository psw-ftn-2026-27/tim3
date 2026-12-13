namespace Games.Domain.ExplorerExperiences;

// P1: one solving of a challenge, with its source, the XP it awarded and when. Derived from a participation, not stored.
public sealed record ExperienceGain(ExperienceSource Source, int Experience, DateTime GainedAt);
