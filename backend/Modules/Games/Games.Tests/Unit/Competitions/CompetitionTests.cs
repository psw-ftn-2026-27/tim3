using FluentAssertions;
using Games.Domain.Competitions;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Competitions;

public class CompetitionTests
{
    private static readonly Location Square = new(45.2551, 19.8451);
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    private static Competition CreateIndividualCompetition() =>
        new("Trka kroz grad", "Ko će pre do cilja?", CompetitionType.Individual, 500, Square, 10, null, OneHour);

    private static Competition CreateTeamCompetition(int? maxTeamSize) =>
        new("Timska trka", "Koji tim će pre do cilja?", CompetitionType.Team, 500, Square, 10, maxTeamSize, OneHour);

    [Fact]
    public void Competition_is_created_as_a_draft()
    {
        var competition = CreateIndividualCompetition();

        competition.Status.Should().Be(CompetitionStatus.Draft);
    }

    [Theory]
    [InlineData("   ", "Ko će pre do cilja?", 500, 10, 60)]
    [InlineData("Trka kroz grad", "   ", 500, 10, 60)]
    [InlineData("Trka kroz grad", "Ko će pre do cilja?", 0, 10, 60)]
    [InlineData("Trka kroz grad", "Ko će pre do cilja?", 500, 1, 60)]
    [InlineData("Trka kroz grad", "Ko će pre do cilja?", 500, 10, 0)]
    public void Competition_with_missing_text_or_a_number_out_of_range_cannot_be_created(string name, string description,
        int experienceGained, int maxParticipants, int maxDurationInMinutes)
    {
        var creation = () => new Competition(name, description, CompetitionType.Individual, experienceGained, Square,
            maxParticipants, null, TimeSpan.FromMinutes(maxDurationInMinutes));

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Competition_with_the_smallest_allowed_numbers_can_be_created()
    {
        var creation = () => new Competition("Trka kroz grad", "Ko će pre do cilja?", CompetitionType.Individual, 1, Square,
            2, null, TimeSpan.FromMinutes(1));

        creation.Should().NotThrow();
    }

    [Fact]
    public void Competition_without_a_gathering_location_cannot_be_created()
    {
        var creation = () => new Competition("Trka kroz grad", "Ko će pre do cilja?", CompetitionType.Individual, 500, null,
            10, null, OneHour);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Competition_of_an_unknown_type_cannot_be_created()
    {
        var creation = () => new Competition("Trka kroz grad", "Ko će pre do cilja?", (CompetitionType)99, 500, Square,
            10, null, OneHour);

        creation.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public void Team_competition_requires_a_maximum_team_size_of_at_least_two(int? maxTeamSize)
    {
        var creation = () => CreateTeamCompetition(maxTeamSize);

        creation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Individual_competition_cannot_have_a_maximum_team_size()
    {
        var creation = () => new Competition("Trka kroz grad", "Ko će pre do cilja?", CompetitionType.Individual, 500, Square,
            10, 4, OneHour);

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
