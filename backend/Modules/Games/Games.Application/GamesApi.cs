using Games.Application.ExperienceCount;
using Games.Contracts;
using Games.Domain.ExplorerExperiences;

namespace Games.Application;

public sealed class GamesApi : IGamesApi
{
    private readonly ExperienceCountQueries _experienceCountQueries;

    public GamesApi(ExperienceCountQueries experienceCountQueries)
    {
        _experienceCountQueries = experienceCountQueries;
    }

    public async Task<ExplorerAchievements> GetExplorerAchievementsAsync(Guid userId)
    {
        var total = await _experienceCountQueries.GetTotalAsync(userId);
        var earnedTitles = Title.EarnedWith(total.TotalExperience).Select(title => title.Name).ToList();
        return new ExplorerAchievements(total.CurrentTitle, total.TotalExperience, earnedTitles);
    }
}
