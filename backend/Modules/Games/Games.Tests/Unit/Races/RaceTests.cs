using FluentAssertions;
using Games.Domain.Races;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Races;

public class RaceTests
{
    private static readonly DateTime StartedAt = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Boris = Guid.NewGuid();
    private static readonly Guid Ceca = Guid.NewGuid();
    private static readonly Guid Dejan = Guid.NewGuid();
    private static readonly Guid Quiz = Guid.NewGuid();
    private static readonly Guid Hunt = Guid.NewGuid();

    private static Race CreateIndividualRace(params Guid[] players) =>
        new(RaceExamples.IndividualLobby(StartedAt, players), [Quiz, Hunt], StartedAt);

    // Ana and Boris in one team, Ceca and Dejan in the other.
    private static Race CreateTeamRace() =>
        new(RaceExamples.TeamLobby(StartedAt, [Ana, Boris], [Ceca, Dejan]), [Quiz, Hunt], StartedAt);

    private static void SolveChain(Race race, Guid explorerId, DateTime now)
    {
        race.RecordSolved(explorerId, Quiz, now);
        race.RecordSolved(explorerId, Hunt, now);
    }

    [Fact]
    public void Race_does_not_begin_before_the_countdown_runs_out()
    {
        var lobby = RaceExamples.IndividualLobby(StartedAt, Ana, Boris);

        var beginning = () => new Race(lobby, [Quiz, Hunt], StartedAt.AddSeconds(-1));

        beginning.Should().Throw<DomainException>();
    }

    [Fact]
    public void Teams_of_the_lobby_race_as_participants_with_all_their_members()
    {
        var lobby = RaceExamples.TeamLobby(StartedAt, [Ana, Boris], [Ceca, Dejan]);

        var race = new Race(lobby, [Quiz, Hunt], StartedAt);

        race.Participants.Select(participant => participant.TeamId).Should().Equal(lobby.Teams.Select(team => (Guid?)team.Id));
        race.ParticipantOf(Ana).Should().BeSameAs(race.ParticipantOf(Boris));
        race.ParticipantOf(Ana).Should().NotBeSameAs(race.ParticipantOf(Ceca));
    }

    [Fact]
    public void Player_finishes_only_when_every_challenge_in_the_chain_is_solved()
    {
        var race = CreateIndividualRace(Ana, Boris);

        race.RecordSolved(Ana, Quiz, StartedAt.AddMinutes(5));
        var finishedAfterFirst = race.ParticipantOf(Ana)!.FinishedAt;
        race.RecordSolved(Ana, Hunt, StartedAt.AddMinutes(10));

        finishedAfterFirst.Should().BeNull();
        race.ParticipantOf(Ana)!.FinishedAt.Should().Be(StartedAt.AddMinutes(10));
    }

    [Fact]
    public void Team_finishes_when_its_members_together_have_solved_the_chain()
    {
        var race = CreateTeamRace();

        race.RecordSolved(Ana, Quiz, StartedAt.AddMinutes(5));
        race.RecordSolved(Boris, Hunt, StartedAt.AddMinutes(10));

        race.ParticipantOf(Ana)!.FinishedAt.Should().Be(StartedAt.AddMinutes(10));
        race.ParticipantOf(Ceca)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public void Challenge_solved_by_a_teammate_cannot_be_solved_again()
    {
        var race = CreateTeamRace();
        race.RecordSolved(Ana, Quiz, StartedAt.AddMinutes(5));

        var solving = () => race.RecordSolved(Boris, Quiz, StartedAt.AddMinutes(6));

        solving.Should().Throw<DomainException>();
        race.ParticipantOf(Boris)!.SolvedChallengeIds.Should().Equal(Quiz);
    }

    [Fact]
    public void Places_follow_the_order_of_finishing()
    {
        var race = CreateIndividualRace(Ana, Boris, Ceca);

        SolveChain(race, Boris, StartedAt.AddMinutes(20));
        SolveChain(race, Ceca, StartedAt.AddMinutes(21));
        SolveChain(race, Ana, StartedAt.AddMinutes(22));

        race.ParticipantOf(Boris)!.Place.Should().Be(1);
        race.ParticipantOf(Ceca)!.Place.Should().Be(2);
        race.ParticipantOf(Ana)!.Place.Should().Be(3);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(50)]
    public void After_the_first_finish_the_race_lasts_half_the_time_the_first_needed_even_past_its_longest_duration(int firstNeededMinutes)
    {
        var race = CreateIndividualRace(Ana, Boris);
        var firstFinishedAt = StartedAt.AddMinutes(firstNeededMinutes);

        SolveChain(race, Ana, firstFinishedAt);

        var end = firstFinishedAt.AddMinutes(firstNeededMinutes / 2.0);
        race.StateAt(end.AddSeconds(-1)).Should().Be(RaceState.Playing);
        race.StateAt(end).Should().Be(RaceState.Closed);
    }

    [Fact]
    public void Race_in_which_nobody_finishes_closes_after_its_longest_duration()
    {
        var race = CreateIndividualRace(Ana, Boris);
        var end = StartedAt + RaceExamples.MaxDuration;

        var beforeTheEnd = race.StateAt(end.AddSeconds(-1));
        var atTheEnd = race.StateAt(end);

        beforeTheEnd.Should().Be(RaceState.Playing);
        atTheEnd.Should().Be(RaceState.Closed);
    }

    [Fact]
    public void Race_closes_as_soon_as_everybody_has_finished_or_abandoned_it()
    {
        var race = CreateIndividualRace(Ana, Boris);
        SolveChain(race, Ana, StartedAt.AddMinutes(20));

        race.Abandon(Boris, StartedAt.AddMinutes(21));

        race.ClosedAt.Should().Be(StartedAt.AddMinutes(21));
        race.StateAt(StartedAt.AddMinutes(21)).Should().Be(RaceState.Closed);
    }

    [Fact]
    public void Team_competes_until_its_last_member_abandons_the_race()
    {
        var race = CreateTeamRace();
        race.Abandon(Ana, StartedAt.AddMinutes(5));

        var anaCompetes = race.IsCompeting(Ana, StartedAt.AddMinutes(6));
        var borisCompetes = race.IsCompeting(Boris, StartedAt.AddMinutes(6));

        anaCompetes.Should().BeFalse();
        borisCompetes.Should().BeTrue();
        race.ClosedAt.Should().BeNull();
    }

    [Fact]
    public void Explorer_outside_the_race_cannot_solve_a_challenge_from_its_chain()
    {
        var race = CreateIndividualRace(Ana, Boris);

        var solving = () => race.RecordSolved(Ceca, Quiz, StartedAt.AddMinutes(5));

        solving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_who_abandoned_the_race_cannot_solve_a_challenge_from_its_chain()
    {
        var race = CreateIndividualRace(Ana, Boris);
        race.Abandon(Ana, StartedAt.AddMinutes(4));

        var solving = () => race.RecordSolved(Ana, Quiz, StartedAt.AddMinutes(5));

        solving.Should().Throw<DomainException>();
        race.ParticipantOf(Ana)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public void Nobody_solves_a_challenge_after_the_end_of_the_race()
    {
        var race = CreateIndividualRace(Ana, Boris);

        var solving = () => race.RecordSolved(Ana, Quiz, StartedAt + RaceExamples.MaxDuration);

        solving.Should().Throw<DomainException>();
        race.ParticipantOf(Ana)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public void Challenge_from_outside_the_chain_is_not_counted_in_the_race()
    {
        var race = CreateIndividualRace(Ana, Boris);

        var solving = () => race.RecordSolved(Ana, Guid.NewGuid(), StartedAt.AddMinutes(5));

        solving.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_who_finished_can_no_longer_abandon_the_race()
    {
        var race = CreateIndividualRace(Ana, Boris);
        SolveChain(race, Ana, StartedAt.AddMinutes(20));

        var abandoning = () => race.Abandon(Ana, StartedAt.AddMinutes(21));

        abandoning.Should().Throw<DomainException>();
    }
}
