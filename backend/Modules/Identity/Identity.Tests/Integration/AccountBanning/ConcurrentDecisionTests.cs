using FluentAssertions;
using Identity.Core;
using Identity.Core.BanHistories;
using Identity.Infrastructure;
using Identity.Tests.Integration.Seeds;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Identity.Tests.Integration.AccountBanning;

// Two requests cannot be made to overlap reliably through HTTP. Each scope here stands for the request of
// one administrator: both read the account before either saves. The Act is the save of the later one.
public sealed class ConcurrentDecisionTests : BaseIntegrationTest
{
    private static readonly Guid FirstAdministrator = WellKnownUsers.Administrator;
    private static readonly Guid SecondAdministrator = Guid.NewGuid();

    public ConcurrentDecisionTests(IdentityApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Of_two_simultaneous_bans_of_a_user_with_a_history_only_the_first_is_saved()
    {
        using var firstRequest = Factory.Services.CreateScope();
        using var secondRequest = Factory.Services.CreateScope();
        var earlierBan = BanHistorySeed.FourthExplorerWithExpiredBan.Bans.Single();
        Ban(await LoadHistoryAsync(firstRequest, WellKnownUsers.FourthExplorer), FirstAdministrator);
        Ban(await LoadHistoryAsync(secondRequest, WellKnownUsers.FourthExplorer), SecondAdministrator);
        await SaveAsync(firstRequest);

        var secondSave = () => SaveAsync(secondRequest);

        await secondSave.Should().ThrowAsync<DomainException>();
        var newBans = (await StoredHistoriesAsync(WellKnownUsers.FourthExplorer)).Should().ContainSingle().Subject
            .Bans.Where(ban => ban.Id != earlierBan.Id);
        newBans.Should().ContainSingle().Which.BannedBy.Should().Be(FirstAdministrator);
    }

    [Fact]
    public async Task Of_two_simultaneous_first_bans_of_a_user_only_the_first_is_saved()
    {
        using var firstRequest = Factory.Services.CreateScope();
        using var secondRequest = Factory.Services.CreateScope();
        Ban(await StartHistoryAsync(firstRequest, WellKnownUsers.Explorer), FirstAdministrator);
        Ban(await StartHistoryAsync(secondRequest, WellKnownUsers.Explorer), SecondAdministrator);
        await SaveAsync(firstRequest);

        var secondSave = () => SaveAsync(secondRequest);

        await secondSave.Should().ThrowAsync<DomainException>();
        var history = (await StoredHistoriesAsync(WellKnownUsers.Explorer)).Should().ContainSingle().Subject;
        history.Bans.Should().ContainSingle().Which.BannedBy.Should().Be(FirstAdministrator);
    }

    [Fact]
    public async Task Of_two_simultaneous_lifts_of_a_ban_only_the_first_is_saved()
    {
        using var firstRequest = Factory.Services.CreateScope();
        using var secondRequest = Factory.Services.CreateScope();
        (await LoadHistoryAsync(firstRequest, WellKnownUsers.ThirdExplorer)).Lift(FirstAdministrator, DateTime.UtcNow);
        (await LoadHistoryAsync(secondRequest, WellKnownUsers.ThirdExplorer)).Lift(SecondAdministrator, DateTime.UtcNow);
        await SaveAsync(firstRequest);

        var secondSave = () => SaveAsync(secondRequest);

        await secondSave.Should().ThrowAsync<DomainException>();
        var history = (await StoredHistoriesAsync(WellKnownUsers.ThirdExplorer)).Should().ContainSingle().Subject;
        history.Bans.Should().ContainSingle().Which.LiftedBy.Should().Be(FirstAdministrator);
    }

    private static async Task<BanHistory> LoadHistoryAsync(IServiceScope request, Guid userId)
    {
        var repository = request.ServiceProvider.GetRequiredService<IBanHistoryRepository>();
        return (await repository.GetByUserAsync(userId))!;
    }

    private static async Task<BanHistory> StartHistoryAsync(IServiceScope request, Guid userId)
    {
        var repository = request.ServiceProvider.GetRequiredService<IBanHistoryRepository>();
        (await repository.GetByUserAsync(userId)).Should().BeNull();
        var history = new BanHistory(userId);
        repository.Add(history);
        return history;
    }

    private static void Ban(BanHistory history, Guid administratorId)
    {
        history.Ban(new BanDecision(BanDuration.SevenDays, "Spam", administratorId, DateTime.UtcNow), false);
    }

    private static Task SaveAsync(IServiceScope request)
    {
        return request.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
    }

    private async Task<List<BanHistory>> StoredHistoriesAsync(Guid userId)
    {
        using var context = Factory.CreateContext<IdentityModuleDbContext>();
        return await context.BanHistories.Include(history => history.Bans)
            .Where(history => history.UserId == userId).ToListAsync();
    }
}
