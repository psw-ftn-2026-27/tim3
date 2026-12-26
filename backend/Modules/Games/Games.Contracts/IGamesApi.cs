namespace Games.Contracts;

// The only part of Games other modules may see.
public interface IGamesApi
{
    // The achievements of the user for display on their profile. A user without any XP, or one Games
    // does not know, has the first title and 0 XP; whether the user exists is not checked.
    Task<ExplorerAchievements> GetExplorerAchievementsAsync(Guid userId);
}
