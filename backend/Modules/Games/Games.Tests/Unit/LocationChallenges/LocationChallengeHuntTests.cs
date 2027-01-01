using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.ExplorerExperiences;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Games.Domain.Races;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Tests.Unit.Races;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.LocationChallenges;

public class LocationChallengeHuntTests
{
    private const double MetresPerDegreeOfLatitude = 111195;

    private static readonly Guid ExplorerId = Guid.NewGuid();
    private static readonly Location Start = new(45.2517, 19.8634);
    private static readonly DateTime Now = new(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);

    private static Location NorthOfStart(double metres) =>
        new(Start.Latitude + metres / MetresPerDegreeOfLatitude, Start.Longitude);

    private static LocationChallenge CreateChallenge() =>
        new("Tajne tvrđave", Start, 300,
            [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120)),
             new HiddenPoint("/api/media/images/kapija.jpg", NorthOfStart(-60))]);

    private static LocationChallengeParticipation CreateParticipation(LocationChallenge challenge) =>
        new(ExplorerId, challenge.Id, new SearchCircle(Start, 150));

    private static ExplorerExperience CreateExplorerExperience() => new(ExplorerId, 0);

    [Fact]
    public void Activation_farther_than_fifty_metres_from_the_start_is_rejected()
    {
        var challenge = CreateChallenge();

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], null, null, null, NorthOfStart(52), 0, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_from_a_competition_cannot_be_activated_outside_a_race()
    {
        var challenge = new LocationChallenge("Tajne tvrđave", Start, 0,
            [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120))], new ChainMembership(ChainKind.Competition, Guid.NewGuid()));

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], null, null, null, Start, 0, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Solved_challenge_cannot_be_activated_again()
    {
        var challenge = CreateChallenge();
        var solved = CreateParticipation(challenge);
        solved.Discover(challenge.HiddenPoints[0].Id, 2, 300, Now);
        solved.Discover(challenge.HiddenPoints[1].Id, 2, 300, Now);

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [solved], null, null, null, Start, 0, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_with_an_active_challenge_cannot_activate_another()
    {
        var challenge = CreateChallenge();
        var active = CreateParticipation(CreateChallenge());

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [active], null, null, null, Start, 0, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Activating_the_challenge_that_is_already_active_resumes_it()
    {
        var challenge = CreateChallenge();
        var active = CreateParticipation(challenge);

        var participation = new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [active], null, null, null, NorthOfStart(500), 0, Now);

        participation.Should().BeSameAs(active);
    }

    [Fact]
    public void Search_circle_is_centred_on_the_start_and_reaches_the_farthest_point_plus_the_extra_metres()
    {
        var challenge = CreateChallenge();

        var participation = new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], null, null, null, NorthOfStart(45), 37.5, Now);

        participation.ExplorerId.Should().Be(ExplorerId);
        participation.LocationChallengeId.Should().Be(challenge.Id);
        participation.Status.Should().Be(LocationChallengeParticipationStatus.Active);
        participation.SearchCircle.Center.Should().Be(Start);
        participation.SearchCircle.Radius.Should().BeApproximately(120 + 37.5, 1);
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(100.5)]
    public void Search_circle_cannot_be_enlarged_by_less_than_zero_or_more_than_a_hundred_metres(double extraMetres)
    {
        var challenge = CreateChallenge();

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], null, null, null, Start, extraMetres, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Check_within_five_metres_of_an_undiscovered_point_discovers_it()
    {
        var challenge = CreateChallenge();
        var participation = CreateParticipation(challenge);

        new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, participation, CreateExplorerExperience(), null, null, NorthOfStart(124), Now);

        participation.DiscoveredPointIds.Should().Equal(challenge.HiddenPoints[0].Id);
        participation.Status.Should().Be(LocationChallengeParticipationStatus.Active);
    }

    [Fact]
    public void Check_farther_than_five_metres_from_every_undiscovered_point_is_rejected()
    {
        var challenge = CreateChallenge();
        var participation = CreateParticipation(challenge);

        var check = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, participation, CreateExplorerExperience(), null, null, NorthOfStart(126), Now);

        check.Should().Throw<DomainException>();
        participation.DiscoveredPointIds.Should().BeEmpty();
    }

    [Fact]
    public void Check_in_a_solved_challenge_is_rejected_and_the_solution_stays_unchanged()
    {
        var challenge = CreateChallenge();
        var solved = CreateParticipation(challenge);
        solved.Discover(challenge.HiddenPoints[0].Id, 2, 300, Now);
        solved.Discover(challenge.HiddenPoints[1].Id, 2, 300, Now);

        var check = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, solved, CreateExplorerExperience(), null, null, NorthOfStart(120), Now.AddMinutes(5));

        check.Should().Throw<DomainException>();
        solved.Status.Should().Be(LocationChallengeParticipationStatus.Solved);
        solved.SolvedAt.Should().Be(Now);
        solved.DiscoveredPointIds.Should().HaveCount(2);
    }

    [Fact]
    public void Discovering_the_last_point_records_the_solution_with_its_time_and_experience()
    {
        var challenge = CreateChallenge();
        var participation = CreateParticipation(challenge);
        participation.Discover(challenge.HiddenPoints[0].Id, 2, 300, Now.AddMinutes(-10));

        new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, participation, CreateExplorerExperience(), null, null, NorthOfStart(-60), Now);

        participation.Status.Should().Be(LocationChallengeParticipationStatus.Solved);
        participation.SolvedAt.Should().Be(Now);
        participation.ExperienceGained.Should().Be(300);
    }

    [Fact]
    public void Discovering_the_last_point_increases_the_total_experience_by_the_experience_of_the_challenge()
    {
        var challenge = CreateChallenge();
        var participation = CreateParticipation(challenge);
        participation.Discover(challenge.HiddenPoints[0].Id, 2, 300, Now.AddMinutes(-10));
        var explorerExperience = new ExplorerExperience(ExplorerId, 100);

        new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, participation, explorerExperience, null, null, NorthOfStart(-60), Now);

        explorerExperience.TotalExperience.Should().Be(100 + challenge.ExperienceGained);
    }

    [Fact]
    public void Location_challenge_from_a_chain_cannot_be_activated_while_another_challenge_in_its_chain_is_active()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-1));
        var challenge = new LocationChallenge("Tajne tvrđave", Start, 300,
            [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120))], new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        var thematicParticipation = new ThematicChallengeParticipation(ExplorerId, thematicChallenge.Id);
        thematicParticipation.Activate(Guid.NewGuid());

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], new ThematicChallengeChain(thematicChallenge,
            thematicParticipation, []), null, null, Start, 0, Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Location_challenge_from_a_chain_activated_far_from_its_start_does_not_become_active_in_the_chain()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-1));
        var challenge = new LocationChallenge("Tajne tvrđave", Start, 300,
            [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120))], new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        var thematicParticipation = new ThematicChallengeParticipation(ExplorerId, thematicChallenge.Id);

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], new ThematicChallengeChain(thematicChallenge,
            thematicParticipation, []), null, null, NorthOfStart(500), 0, Now);

        activation.Should().Throw<DomainException>();
        thematicParticipation.ActiveChallengeId.Should().BeNull();
    }

    [Fact]
    public void Location_challenge_from_a_chain_cannot_be_solved_once_its_thematic_challenge_has_expired()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-7));
        var challenge = new LocationChallenge("Tajne tvrđave", Start, 300,
            [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120))], new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        var thematicParticipation = new ThematicChallengeParticipation(ExplorerId, thematicChallenge.Id);
        thematicParticipation.Activate(challenge.Id);
        var participation = CreateParticipation(challenge);

        var check = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).CheckLocation(challenge, participation, CreateExplorerExperience(),
            new ThematicChallengeChain(thematicChallenge, thematicParticipation, [challenge.Id]), null, NorthOfStart(120), Now);

        check.Should().Throw<DomainException>();
        participation.DiscoveredPointIds.Should().BeEmpty();
    }

    private static LocationChallenge CreateRaceChallenge() =>
        new("Tajne tvrđave", Start, 0, [new HiddenPoint("/api/media/images/sat.jpg", NorthOfStart(120))],
            new ChainMembership(ChainKind.Competition, Guid.NewGuid()));

    private static CompetitionRun CreateRun(LocationChallenge challenge)
    {
        var lobby = RaceExamples.IndividualLobby(Now, ExplorerId, Guid.NewGuid());
        return RaceExamples.RunOf(lobby, new Race(lobby, [challenge.Id, Guid.NewGuid()], Now), 500);
    }

    [Fact]
    public void Discovering_the_last_point_of_a_challenge_in_a_race_is_recorded_in_the_race()
    {
        var challenge = CreateRaceChallenge();
        var run = CreateRun(challenge);
        var hunt = new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace());
        var participation = hunt.Activate(ExplorerId, challenge, [], null, run.Lobby.Id, run.Race, Start, 0, Now);

        hunt.CheckLocation(challenge, participation, CreateExplorerExperience(), null, run, NorthOfStart(120), Now);

        participation.LobbyId.Should().Be(run.Lobby.Id);
        run.Race.ParticipantOf(ExplorerId)!.SolvedChallengeIds.Should().Equal(challenge.Id);
    }

    [Fact]
    public void Check_after_the_end_of_the_race_discovers_nothing()
    {
        var challenge = CreateRaceChallenge();
        var run = CreateRun(challenge);
        var hunt = new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace());
        var participation = hunt.Activate(ExplorerId, challenge, [], null, run.Lobby.Id, run.Race, Start, 0, Now);

        var check = () => hunt.CheckLocation(challenge, participation, CreateExplorerExperience(), null, run, NorthOfStart(120), run.Race.EndsAt);

        check.Should().Throw<DomainException>();
        participation.DiscoveredPointIds.Should().BeEmpty();
    }

    [Fact]
    public void Explorer_who_is_competing_cannot_activate_a_challenge_outside_the_race()
    {
        var challenge = CreateChallenge();
        var race = CreateRun(challenge).Race;

        var activation = () => new LocationChallengeHunt(new ThematicChallengePlay(), new CompetitionRace()).Activate(ExplorerId, challenge, [], null, null, race, Start, 0, Now);

        activation.Should().Throw<DomainException>();
    }
}
