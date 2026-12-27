using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Social.Contracts;
using Social.Infrastructure.Persistence;
using Social.Tests.Integration.Seeds;
using Xunit;

namespace Social.Tests.Integration;

// Other modules reach Social only through ISocialApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class SocialApiTests : BaseIntegrationTest
{
    public SocialApiTests(SocialApiFactory factory) : base(factory)
    {
        Factory.Reseed<SocialDbContext>([.. ClubSeed.All, .. ClubActivitySeed.All]);
    }

    [Fact]
    public async Task A_club_with_outings_on_two_days_is_one_active_club_in_the_period_and_in_the_week()
    {
        var period = new DateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var weekWithTwoWalkersOutings = new DateRange(new DateOnly(2026, 11, 2), new DateOnly(2026, 11, 8));
        var weekWithoutOutings = new DateRange(new DateOnly(2026, 11, 9), new DateOnly(2026, 11, 15));
        using var scope = Factory.Services.CreateScope();
        var socialApi = scope.ServiceProvider.GetRequiredService<ISocialApi>();

        var counts = await socialApi.GetActiveClubCountsAsync([period, weekWithTwoWalkersOutings, weekWithoutOutings]);

        counts.Should().Equal(
            new ActiveClubCount(period, 2),
            new ActiveClubCount(weekWithTwoWalkersOutings, 1),
            new ActiveClubCount(weekWithoutOutings, 0));
    }
}
