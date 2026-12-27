using Games.Contracts;
using Social.Tests.Integration.Seeds;

namespace Social.Tests.Integration;

// Stands in for Games at the contract boundary, so Social's tests control which achievements each
// user has earned without seeding another module's database. Mirrors the real contract's semantics:
// a user without any XP, or one Games does not know, has the first title and 0 XP.
public sealed class FakeGamesApi : IGamesApi
{
    public Task<List<DailySolvedChallenges>> GetDailySolvedChallengesAsync(DateOnly from, DateOnly to)
    {
        return Task.FromResult(new List<DailySolvedChallenges>());
    }

    public Task<ExplorerAchievements> GetExplorerAchievementsAsync(Guid userId)
    {
        var seeded = AchievementStubSeed.All.FirstOrDefault(entry => entry.UserId == userId);
        return Task.FromResult(seeded.Achievements ?? AchievementStubSeed.NoXp);
    }
}
