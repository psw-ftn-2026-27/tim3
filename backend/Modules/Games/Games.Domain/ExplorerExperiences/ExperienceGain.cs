namespace Games.Domain.ExplorerExperiences;

// P1: one solving of a challenge, or one finished competition, with its source, the XP it awarded and when. Derived from
// a participation, not stored. The lobby is set only for a competition, for the link to its result.
public sealed record ExperienceGain(ExperienceSource Source, int Experience, DateTime GainedAt, Guid? LobbyId = null);
