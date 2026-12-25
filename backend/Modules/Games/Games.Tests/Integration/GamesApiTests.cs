using FluentAssertions;
using Games.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Games.Tests.Integration;

// Other modules reach Games only through IGamesApi, so the contract is tested the way
// they call it: resolved from the host's container, one call per test.
public class GamesApiTests : BaseIntegrationTest
{
    public GamesApiTests(GamesApiFactory factory) : base(factory) { }

    // On 1 November two more quizzes are answered but not finished, and on 15 November one hidden
    // point is found in a challenge that stays unsolved.
    [Fact]
    public async Task Only_solved_challenges_are_counted_and_each_participant_of_a_social_challenge_counts()
    {
        using var scope = Factory.Services.CreateScope();
        var gamesApi = scope.ServiceProvider.GetRequiredService<IGamesApi>();

        var solved = await gamesApi.GetDailySolvedChallengesAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 20));

        solved.Should().Equal(
            new DailySolvedChallenges(new DateOnly(2026, 11, 1), 3),
            new DailySolvedChallenges(new DateOnly(2026, 11, 10), 1),
            new DailySolvedChallenges(new DateOnly(2026, 11, 11), 1),
            new DailySolvedChallenges(new DateOnly(2026, 11, 14), 1),
            new DailySolvedChallenges(new DateOnly(2026, 11, 20), 3));
    }
}
