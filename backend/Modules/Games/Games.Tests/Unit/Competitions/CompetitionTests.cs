using FluentAssertions;
using Games.Domain.Competitions;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Competitions;

public class CompetitionTests
{
    private static readonly CompetitionDetails Details = new("Trka kroz grad", "Ko će pre do cilja?", 500);
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    private static Competition CreateIndividualCompetition() =>
        new(Details, CompetitionType.Individual, Square, new ParticipantLimits(10, null), OneHour);

    private static Competition CreateTeamCompetition(int? maxTeamSize) =>
        new(Details, CompetitionType.Team, Square, new ParticipantLimits(10, maxTeamSize), OneHour);

    // Takes a draft to the given status through allowed transitions only.
    private static void MoveTo(Competition competition, CompetitionStatus status)
    {
        if (status is CompetitionStatus.Active or CompetitionStatus.Retired)
        {
            competition.Publish();
        }
        if (status == CompetitionStatus.Retired)
        {
            competition.Retire();
        }
        if (status == CompetitionStatus.Archived)
        {
            competition.Archive();
        }
    }

    [Fact]
    public void Competition_is_created_as_a_draft()
    {
        var competition = CreateIndividualCompetition();

        competition.Status.Should().Be(CompetitionStatus.Draft);
    }

    [Fact]
    public void Competition_without_a_maximum_duration_cannot_be_created()
    {
        var creation = () => new Competition(Details, CompetitionType.Individual, Square,
            new ParticipantLimits(10, null), TimeSpan.Zero);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Competition_without_a_gathering_location_cannot_be_created()
    {
        var creation = () => new Competition(Details, CompetitionType.Individual, null,
            new ParticipantLimits(10, null), OneHour);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Competition_of_an_unknown_type_cannot_be_created()
    {
        var creation = () => new Competition(Details, (CompetitionType)99, Square,
            new ParticipantLimits(10, null), OneHour);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Team_competition_requires_a_maximum_team_size()
    {
        var creation = () => CreateTeamCompetition(null);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Individual_competition_cannot_have_a_maximum_team_size()
    {
        var creation = () => new Competition(Details, CompetitionType.Individual, Square,
            new ParticipantLimits(10, 4), OneHour);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Team_competition_accepts_a_social_challenge_that_requires_a_whole_team()
    {
        var competition = CreateTeamCompetition(4);

        var check = () => competition.EnsureAcceptsSocialChallenge(4);

        check.Should().NotThrow();
    }

    [Fact]
    public void Team_competition_rejects_a_social_challenge_that_requires_more_people_than_a_team_has()
    {
        var competition = CreateTeamCompetition(4);

        var check = () => competition.EnsureAcceptsSocialChallenge(5);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Team_competition_rejects_quizzes_and_location_challenges()
    {
        var competition = CreateTeamCompetition(4);

        var check = () => competition.EnsureAcceptsIndividualChallenge();

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Individual_competition_accepts_quizzes_and_location_challenges()
    {
        var competition = CreateIndividualCompetition();

        var check = () => competition.EnsureAcceptsIndividualChallenge();

        check.Should().NotThrow();
    }

    [Fact]
    public void Individual_competition_rejects_social_challenges()
    {
        var competition = CreateIndividualCompetition();

        var check = () => competition.EnsureAcceptsSocialChallenge(2);

        check.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_draft_competition_becomes_active()
    {
        var competition = CreateIndividualCompetition();

        competition.Publish();

        competition.Status.Should().Be(CompetitionStatus.Active);
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_a_draft_cannot_be_published(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.Publish();

        attempt.Should().Throw<DomainException>();
        competition.Status.Should().Be(status);
    }

    [Fact]
    public void Retired_active_competition_becomes_retired()
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, CompetitionStatus.Active);

        competition.Retire();

        competition.Status.Should().Be(CompetitionStatus.Retired);
    }

    [Theory]
    [InlineData(CompetitionStatus.Draft)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_active_cannot_be_retired(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.Retire();

        attempt.Should().Throw<DomainException>();
        competition.Status.Should().Be(status);
    }

    [Fact]
    public void Reactivated_retired_competition_becomes_active()
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, CompetitionStatus.Retired);

        competition.Reactivate();

        competition.Status.Should().Be(CompetitionStatus.Active);
    }

    [Theory]
    [InlineData(CompetitionStatus.Draft)]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_retired_cannot_be_reactivated(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.Reactivate();

        attempt.Should().Throw<DomainException>();
        competition.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(CompetitionStatus.Draft)]
    [InlineData(CompetitionStatus.Retired)]
    public void Draft_or_retired_competition_can_be_archived(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        competition.Archive();

        competition.Status.Should().Be(CompetitionStatus.Archived);
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Archived)]
    public void Active_or_archived_competition_cannot_be_archived(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.Archive();

        attempt.Should().Throw<DomainException>();
        competition.Status.Should().Be(status);
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_a_draft_cannot_be_deleted(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.EnsureDeletable();

        attempt.Should().Throw<DomainException>();
    }

    [Fact]
    public void Draft_competition_can_be_deleted()
    {
        var competition = CreateIndividualCompetition();

        var check = () => competition.EnsureDeletable();

        check.Should().NotThrow();
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Data_of_a_competition_that_is_not_a_draft_cannot_be_changed(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.Edit(new CompetitionDetails("Nova trka", "Novi opis.", 100), Square,
            new ParticipantLimits(5, null), OneHour, 0);

        attempt.Should().Throw<DomainException>();
        competition.Details.Should().Be(Details);
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_a_draft_rejects_social_challenges(CompetitionStatus status)
    {
        var competition = CreateTeamCompetition(4);
        MoveTo(competition, status);

        var attempt = () => competition.EnsureAcceptsSocialChallenge(4);

        attempt.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Competition_that_is_not_a_draft_rejects_quizzes_and_location_challenges(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.EnsureAcceptsIndividualChallenge();

        attempt.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(CompetitionStatus.Active)]
    [InlineData(CompetitionStatus.Retired)]
    [InlineData(CompetitionStatus.Archived)]
    public void Challenge_cannot_be_removed_from_a_competition_that_is_not_a_draft(CompetitionStatus status)
    {
        var competition = CreateIndividualCompetition();
        MoveTo(competition, status);

        var attempt = () => competition.EnsureChainEditable();

        attempt.Should().Throw<DomainException>();
    }
}
