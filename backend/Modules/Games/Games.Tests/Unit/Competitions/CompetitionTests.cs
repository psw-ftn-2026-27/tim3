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
}
