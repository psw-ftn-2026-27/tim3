using Exploration.Domain.Tours;
using FluentAssertions;
using Shared.Tests;
using Xunit;

namespace Exploration.Tests.Unit.Tours;

public class NextTourPolicyTests
{
    private static readonly Guid CommonNextId = Guid.NewGuid();
    private static readonly Guid NewestId = Guid.NewGuid();
    private static readonly Guid MostPopularId = Guid.NewGuid();

    [Fact]
    public void Tour_that_is_bought_completed_dismissed_own_or_not_published_is_skipped()
    {
        var bought = Guid.NewGuid();
        var completed = Guid.NewGuid();
        var dismissed = Guid.NewGuid();
        var own = Guid.NewGuid();
        var notPublished = Guid.NewGuid();
        var candidates = new NextTourCandidates([bought, completed, dismissed, own, notPublished, CommonNextId], [], []);
        var facts = new NextTourFacts(
            WellKnownUsers.Explorer,
            new Dictionary<Guid, Guid>
            {
                [bought] = WellKnownUsers.SecondExplorer,
                [completed] = WellKnownUsers.SecondExplorer,
                [dismissed] = WellKnownUsers.SecondExplorer,
                [own] = WellKnownUsers.Explorer,
                [CommonNextId] = WellKnownUsers.SecondExplorer
            },
            [bought],
            [completed],
            [dismissed]);

        var nextTour = new NextTourPolicy().Choose(candidates, facts);

        nextTour.Should().Be(new NextTour(CommonNextId, NextTourReason.CommonNext));
    }

    public static TheoryData<NextTourCandidates, NextTour> CandidatesWithExpectedTour => new()
    {
        { new([CommonNextId], [NewestId], [MostPopularId]), new(CommonNextId, NextTourReason.CommonNext) },
        { new([], [NewestId], [MostPopularId]), new(NewestId, NextTourReason.NewestBySameAuthor) },
        { new([], [], [MostPopularId]), new(MostPopularId, NextTourReason.MostPopular) }
    };

    [Theory]
    [MemberData(nameof(CandidatesWithExpectedTour))]
    public void Common_next_tour_comes_before_the_newest_by_the_author_and_that_one_before_the_most_popular(
        NextTourCandidates candidates, NextTour expected)
    {
        var facts = new NextTourFacts(
            WellKnownUsers.Explorer,
            new Dictionary<Guid, Guid>
            {
                [CommonNextId] = WellKnownUsers.SecondExplorer,
                [NewestId] = WellKnownUsers.SecondExplorer,
                [MostPopularId] = WellKnownUsers.SecondExplorer
            },
            [],
            [],
            []);

        var nextTour = new NextTourPolicy().Choose(candidates, facts);

        nextTour.Should().Be(expected);
    }
}
