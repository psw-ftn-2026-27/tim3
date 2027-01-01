using FluentAssertions;
using Games.Domain.Lobbies;
using Games.Domain.Races;
using Shared.Domain.Exceptions;
using Xunit;

namespace Games.Tests.Unit.Races;

public class CompetitionRaceTests
{
    private const int CompetitionExperience = 501;
    private static readonly DateTime StartedAt = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Boris = Guid.NewGuid();
    private static readonly Guid Ceca = Guid.NewGuid();
    private static readonly Guid Dejan = Guid.NewGuid();
    private static readonly Guid Quiz = Guid.NewGuid();

    private readonly CompetitionRace _competitionRace = new();

    private static CompetitionRun CreateRun(Lobby lobby, params Guid[] rewardedToday) =>
        RaceExamples.RunOf(lobby, new Race(lobby, [Quiz], StartedAt), CompetitionExperience, rewardedToday);

    private static int TotalOf(CompetitionRun run, Guid explorerId) =>
        run.MemberExperiences.Single(experience => experience.ExplorerId == explorerId).TotalExperience;

    private static int? GainOf(CompetitionRun run, Guid explorerId) =>
        run.Race.ParticipantOf(explorerId)!.Members.Single(member => member.ExplorerId == explorerId).ExperienceGained;

    [Fact]
    public void First_three_places_bring_all_half_and_a_quarter_of_the_experience_rounded_down_and_the_others_none()
    {
        var run = CreateRun(RaceExamples.IndividualLobby(StartedAt, Ana, Boris, Ceca, Dejan));

        _competitionRace.RecordSolved(Quiz, run, Ana, StartedAt.AddMinutes(10));
        _competitionRace.RecordSolved(Quiz, run, Boris, StartedAt.AddMinutes(11));
        _competitionRace.RecordSolved(Quiz, run, Ceca, StartedAt.AddMinutes(12));
        _competitionRace.RecordSolved(Quiz, run, Dejan, StartedAt.AddMinutes(13));

        TotalOf(run, Ana).Should().Be(501);
        TotalOf(run, Boris).Should().Be(250);
        TotalOf(run, Ceca).Should().Be(125);
        TotalOf(run, Dejan).Should().Be(0);
    }

    [Fact]
    public void Every_member_who_has_not_abandoned_gets_the_full_experience_for_the_place_of_the_team()
    {
        var run = CreateRun(RaceExamples.TeamLobby(StartedAt, [Ana, Boris, Ceca], [Dejan, Guid.NewGuid()]));
        _competitionRace.Abandon(run.Race, run.Lobby, Ceca, StartedAt.AddMinutes(5));

        _competitionRace.RecordSolved(Quiz, run, Ana, StartedAt.AddMinutes(10));

        TotalOf(run, Ana).Should().Be(CompetitionExperience);
        TotalOf(run, Boris).Should().Be(CompetitionExperience);
        TotalOf(run, Ceca).Should().Be(0);
        GainOf(run, Ceca).Should().BeNull();
    }

    [Fact]
    public void Second_reward_for_the_same_competition_on_the_same_day_is_zero()
    {
        var run = CreateRun(RaceExamples.IndividualLobby(StartedAt, Ana, Boris), rewardedToday: Ana);

        _competitionRace.RecordSolved(Quiz, run, Ana, StartedAt.AddMinutes(10));

        run.Race.ParticipantOf(Ana)!.Place.Should().Be(1);
        GainOf(run, Ana).Should().Be(0);
        TotalOf(run, Ana).Should().Be(0);
    }

    [Fact]
    public void Reward_day_is_the_whole_local_day_of_the_finish()
    {
        var finishedAt = new DateTime(2026, 12, 29, 23, 30, 0, DateTimeKind.Local).ToUniversalTime();

        var day = CompetitionRace.DayOf(finishedAt);

        day.From.Should().Be(new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Local).ToUniversalTime());
        day.To.Should().Be(new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Local).ToUniversalTime());
    }

    [Fact]
    public void First_finish_sets_the_end_of_the_game_in_the_lobby()
    {
        var run = CreateRun(RaceExamples.IndividualLobby(StartedAt, Ana, Boris));

        _competitionRace.RecordSolved(Quiz, run, Ana, StartedAt.AddMinutes(10));

        run.Lobby.StateAt(StartedAt.AddMinutes(15).AddSeconds(-1)).Should().Be(LobbyState.Playing);
        run.Lobby.StateAt(StartedAt.AddMinutes(15)).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Lobby_closes_when_the_last_explorer_abandons_the_race()
    {
        var run = CreateRun(RaceExamples.IndividualLobby(StartedAt, Ana, Boris));
        _competitionRace.Abandon(run.Race, run.Lobby, Ana, StartedAt.AddMinutes(5));

        _competitionRace.Abandon(run.Race, run.Lobby, Boris, StartedAt.AddMinutes(6));

        run.Lobby.StateAt(StartedAt.AddMinutes(6)).Should().Be(LobbyState.Closed);
    }

    [Fact]
    public void Explorer_who_is_competing_cannot_start_a_challenge_outside_the_race()
    {
        var race = new Race(RaceExamples.IndividualLobby(StartedAt, Ana, Boris), [Quiz], StartedAt);

        var activation = () => _competitionRace.EnsureCanActivate(null, Guid.NewGuid(), null, race, Ana, StartedAt.AddMinutes(5));

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Explorer_who_abandoned_the_race_can_start_a_challenge_outside_it()
    {
        var race = new Race(RaceExamples.IndividualLobby(StartedAt, Ana, Boris), [Quiz], StartedAt);
        race.Abandon(Ana, StartedAt.AddMinutes(4));

        var activation = () => _competitionRace.EnsureCanActivate(null, Guid.NewGuid(), null, race, Ana, StartedAt.AddMinutes(5));

        activation.Should().NotThrow();
    }

    [Fact]
    public void Challenge_outside_the_chain_cannot_be_started_in_the_race()
    {
        var race = new Race(RaceExamples.IndividualLobby(StartedAt, Ana, Boris), [Quiz], StartedAt);

        var activation = () => _competitionRace.EnsureCanActivate(null, Guid.NewGuid(), race.LobbyId, race, Ana, StartedAt.AddMinutes(5));

        activation.Should().Throw<DomainException>();
    }
}
