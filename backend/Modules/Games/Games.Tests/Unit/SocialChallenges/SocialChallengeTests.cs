using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.SocialChallenges;

public class SocialChallengeTests
{
    private static readonly ActivePeriod Evening = new(new TimeOnly(18, 0), new TimeOnly(20, 0));
    private static readonly Location Fortress = new(45.2517, 19.8616);

    private static readonly Gathering FiveInTenMeters = new(5, 10);
    private static readonly Completion Bravo = new(300, "Bravo!");

    private static SocialChallenge CreateChallenge() =>
        new("Zalazak na tvrđavi", Evening, FiveInTenMeters, Bravo, Fortress);

    private static SocialChallenge CreateChallengeWithoutLocation() =>
        new("Zalazak na tvrđavi", Evening, FiveInTenMeters, Bravo, null);

    private static SocialChallenge CreateChallengeIn(SocialChallengeStatus status)
    {
        var challenge = CreateChallenge();
        if (status == SocialChallengeStatus.Draft)
        {
            return challenge;
        }

        challenge.Publish();
        if (status == SocialChallengeStatus.Retired)
        {
            challenge.Retire();
        }
        if (status == SocialChallengeStatus.Archived)
        {
            challenge.Archive();
        }
        return challenge;
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Challenge_requires_a_name(string name)
    {
        var creation = () => new SocialChallenge(name, Evening, FiveInTenMeters, Bravo, Fortress);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_without_a_name_is_rejected(string name)
    {
        var challenge = CreateChallenge();

        var update = () => challenge.Update(name, Evening, FiveInTenMeters, Bravo, Fortress);

        update.Should().Throw<DomainException>();
    }

    [Fact]
    public void Draft_challenge_is_created_without_a_location()
    {
        var challenge = CreateChallengeWithoutLocation();

        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
        challenge.Location.Should().BeNull();
    }

    [Fact]
    public void Draft_challenge_is_updated_without_a_location()
    {
        var challenge = CreateChallenge();

        challenge.Update("Zalazak na bedemu", Evening, new Gathering(8, 12), new Completion(500, "Zalazak je vaš!"), null);

        challenge.Name.Should().Be("Zalazak na bedemu");
        challenge.Location.Should().BeNull();
    }

    [Fact]
    public void Challenge_without_a_location_cannot_be_published()
    {
        var challenge = CreateChallengeWithoutLocation();

        var publishing = () => challenge.Publish();

        publishing.Should().Throw<DomainException>();
        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public void Challenge_in_a_thematic_challenge_is_not_published_on_its_own()
    {
        var challenge = new SocialChallenge("Zalazak na tvrđavi", Evening, FiveInTenMeters, Bravo, Fortress, new ChainMembership(ChainKind.ThematicChallenge, Guid.NewGuid()));

        var publishing = () => challenge.Publish();

        publishing.Should().Throw<DomainException>();
        challenge.Status.Should().Be(SocialChallengeStatus.Draft);
    }

    [Fact]
    public void Draft_challenge_with_a_location_is_published()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Draft);

        challenge.Publish();

        challenge.Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_a_draft_cannot_be_published(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var publishing = () => challenge.Publish();

        publishing.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Fact]
    public void Published_challenge_is_retired()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Published);

        challenge.Retire();

        challenge.Status.Should().Be(SocialChallengeStatus.Retired);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_published_cannot_be_retired(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var retiring = () => challenge.Retire();

        retiring.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_challenge_is_published_again()
    {
        var challenge = CreateChallengeIn(SocialChallengeStatus.Retired);

        challenge.Reactivate();

        challenge.Status.Should().Be(SocialChallengeStatus.Published);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_retired_cannot_be_published_again(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var reactivation = () => challenge.Reactivate();

        reactivation.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    public void Published_or_retired_challenge_is_archived(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        challenge.Archive();

        challenge.Status.Should().Be(SocialChallengeStatus.Archived);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Draft_or_already_archived_challenge_cannot_be_archived(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var archiving = () => challenge.Archive();

        archiving.Should().Throw<DomainException>();
        challenge.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Draft)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Draft_or_archived_challenge_can_be_deleted(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var deletionCheck = () => challenge.EnsureDeletable();

        deletionCheck.Should().NotThrow();
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    public void Published_or_retired_challenge_cannot_be_deleted(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var deletionCheck = () => challenge.EnsureDeletable();

        deletionCheck.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(SocialChallengeStatus.Published)]
    [InlineData(SocialChallengeStatus.Retired)]
    [InlineData(SocialChallengeStatus.Archived)]
    public void Challenge_that_is_not_a_draft_cannot_be_changed(SocialChallengeStatus status)
    {
        var challenge = CreateChallengeIn(status);

        var update = () => challenge.Update("Zalazak na bedemu", Evening, new Gathering(8, 12), new Completion(500, "Zalazak je vaš!"), Fortress);

        update.Should().Throw<DomainException>();
        challenge.Name.Should().Be("Zalazak na tvrđavi");
    }

    [Fact]
    public void Challenge_in_a_competition_cannot_award_experience_of_its_own()
    {
        var competition = new ChainMembership(ChainKind.Competition, Guid.NewGuid());

        var creation = () => new SocialChallenge("Zalazak na tvrđavi", Evening, FiveInTenMeters, Bravo, Fortress, competition);

        creation.Should().Throw<DomainException>();
    }
}
