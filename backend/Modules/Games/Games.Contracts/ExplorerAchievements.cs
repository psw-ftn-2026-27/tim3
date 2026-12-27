namespace Games.Contracts;

// The earned titles are ordered from the first to the highest, so the current title is the last one.
public sealed record ExplorerAchievements(string CurrentTitle, int TotalExperience, IReadOnlyList<string> EarnedTitles);
