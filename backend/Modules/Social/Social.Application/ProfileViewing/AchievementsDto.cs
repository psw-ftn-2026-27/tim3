namespace Social.Application.ProfileViewing;

// The achievements shown in the earned-identity block, mirroring Games' contract shape into
// Social's own Application DTO so the contract type never crosses the HTTP boundary. The earned
// titles run from the first to the highest, so the current title is the last one.
public sealed record AchievementsDto(string CurrentTitle, int TotalExperience, IReadOnlyList<string> EarnedTitles);
