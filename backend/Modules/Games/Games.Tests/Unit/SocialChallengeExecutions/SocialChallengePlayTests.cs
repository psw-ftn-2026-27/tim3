using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.ExplorerExperiences;
using Games.Domain.Locations;
using Games.Domain.Races;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.ThematicChallenges;
using Games.Tests.Unit.Races;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.SocialChallengeExecutions;

public class SocialChallengePlayTests
{
    private const double GatheringRadius = 10;
    private const double MetresPerDegreeOfLatitude = 6_371_000 * Math.PI / 180;
    private static readonly Location ChallengeLocation = new(45.2551, 19.8452);
    // The active period is a local time of day, so the moment is set on the local clock.
    private static readonly DateTime Now = new DateTime(2026, 11, 24, 12, 30, 0, DateTimeKind.Local).ToUniversalTime();

    private readonly SocialChallengePlay _play = new(new ThematicChallengePlay(), new CompetitionRace());

    private static SocialChallenge CreateDraftChallenge(int peopleRequired) =>
        new("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(peopleRequired, GatheringRadius), new Completion(300, "Podne je vaše!"), ChallengeLocation);

    private static SocialChallenge CreatePublishedChallenge(int peopleRequired = 2)
    {
        var challenge = CreateDraftChallenge(peopleRequired);
        challenge.Publish();
        return challenge;
    }

    // A position due north of the challenge, the given number of metres away.
    private static Location PositionNorthOfChallenge(double metres) =>
        new(ChallengeLocation.Latitude + metres / MetresPerDegreeOfLatitude, ChallengeLocation.Longitude);

    private SocialChallengeExecution ActivateAt(SocialChallenge challenge, SocialChallengeExecution? current,
        Guid explorerId, DateTime now) =>
        _play.Activate(challenge, current, null, null, null, explorerId, new Position(ChallengeLocation, now), now);

    private static ThematicChallenge CreatePublishedThematicChallenge()
    {
        var thematicChallenge = new ThematicChallenge("Nedelja u Novom Sadu", null, new Place(PlaceKind.City, "Novi Sad"), 500, null);
        thematicChallenge.Publish(Now.AddDays(-1));
        return thematicChallenge;
    }

    private static SocialChallenge CreatePublishedChainChallenge(ThematicChallenge thematicChallenge)
    {
        var challenge = new SocialChallenge("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(2, GatheringRadius), new Completion(300, "Podne je vaše!"), ChallengeLocation, new ChainMembership(ChainKind.ThematicChallenge, thematicChallenge.Id));
        challenge.PublishWithChain();
        return challenge;
    }

    private static ExplorerExperience[] CreateExplorerExperiences() =>
        [new ExplorerExperience(WellKnownUsers.Explorer, 0), new ExplorerExperience(WellKnownUsers.SecondExplorer, 0)];

    [Fact]
    public void Explorer_at_the_gathering_radius_activates_the_challenge()
    {
        var challenge = CreatePublishedChallenge();

        var execution = _play.Activate(challenge, null, null, null, null, WellKnownUsers.Explorer,
            new Position(PositionNorthOfChallenge(GatheringRadius), Now), Now);

        execution.Participants.Should().ContainSingle(participant => participant.ExplorerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public void Explorer_beyond_the_gathering_radius_cannot_activate_the_challenge()
    {
        var challenge = CreatePublishedChallenge();

        var activation = () => _play.Activate(challenge, null, null, null, null, WellKnownUsers.Explorer,
            new Position(PositionNorthOfChallenge(GatheringRadius + 0.1), Now), Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Unpublished_challenge_cannot_be_activated()
    {
        var challenge = CreateDraftChallenge(2);

        var activation = () => _play.Activate(challenge, null, null, null, null, WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Published_challenge_from_a_competition_cannot_be_activated_outside_a_race()
    {
        var challenge = new SocialChallenge("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(2, GatheringRadius), new Completion(0, "Podne je vaše!"), ChallengeLocation, new ChainMembership(ChainKind.Competition, Guid.NewGuid()));
        challenge.PublishWithChain();

        var activation = () => _play.Activate(challenge, null, null, null, null, WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Challenge_cannot_be_activated_outside_its_active_period()
    {
        var challenge = CreatePublishedChallenge();
        var afterThePeriod = new DateTime(2026, 11, 24, 13, 30, 0, DateTimeKind.Local).ToUniversalTime();

        var activation = () => _play.Activate(challenge, null, null, null, null, WellKnownUsers.Explorer,
            new Position(ChallengeLocation, afterThePeriod), afterThePeriod);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Activation_joins_the_explorer_to_the_active_execution()
    {
        var challenge = CreatePublishedChallenge();
        var current = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);

        var execution = ActivateAt(challenge, current, WellKnownUsers.SecondExplorer, Now.AddSeconds(5));

        execution.Should().BeSameAs(current);
        execution.Participants.Select(participant => participant.ExplorerId)
            .Should().BeEquivalentTo([WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer]);
    }

    [Fact]
    public void Activation_without_an_execution_starts_a_new_one()
    {
        var challenge = CreatePublishedChallenge();

        var execution = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);

        execution.ChallengeId.Should().Be(challenge.Id);
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
    }

    [Fact]
    public void Activation_after_five_minutes_of_silence_expires_the_execution_and_starts_a_new_one()
    {
        var challenge = CreatePublishedChallenge();
        var current = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);

        var execution = ActivateAt(challenge, current, WellKnownUsers.SecondExplorer,
            Now + SocialChallengeExecution.ExpiryTime + TimeSpan.FromSeconds(1));

        execution.Should().NotBeSameAs(current);
        execution.Participants.Should().ContainSingle(participant => participant.ExplorerId == WellKnownUsers.SecondExplorer);
        current.Status.Should().Be(SocialChallengeExecutionStatus.Expired);
    }

    [Fact]
    public void Report_that_brings_the_active_count_to_the_people_required_solves_the_execution()
    {
        var challenge = CreatePublishedChallenge(peopleRequired: 2);
        var execution = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);
        ActivateAt(challenge, execution, WellKnownUsers.SecondExplorer, Now.AddSeconds(5));
        var reportedAt = Now.AddSeconds(10);

        _play.Report(challenge, execution, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, reportedAt), reportedAt, [],
            CreateExplorerExperiences(), null, null);

        execution.Status.Should().Be(SocialChallengeExecutionStatus.Solved);
        execution.SolvedAt.Should().Be(reportedAt);
        execution.Participants.Should().OnlyContain(participant => participant.ExperienceGained != null);
    }

    [Fact]
    public void Report_below_the_people_required_does_not_solve_the_execution()
    {
        var challenge = CreatePublishedChallenge(peopleRequired: 3);
        var execution = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);
        ActivateAt(challenge, execution, WellKnownUsers.SecondExplorer, Now.AddSeconds(5));
        var reportedAt = Now.AddSeconds(10);

        _play.Report(challenge, execution, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, reportedAt), reportedAt, [],
            CreateExplorerExperiences(), null, null);

        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
        execution.SolvedAt.Should().BeNull();
    }

    [Fact]
    public void Report_on_a_retired_challenge_does_not_solve_the_execution()
    {
        var challenge = CreatePublishedChallenge(peopleRequired: 2);
        var execution = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);
        ActivateAt(challenge, execution, WellKnownUsers.SecondExplorer, Now.AddSeconds(5));
        challenge.Retire();
        var reportedAt = Now.AddSeconds(10);

        var report = () => _play.Report(challenge, execution, WellKnownUsers.SecondExplorer,
            new Position(ChallengeLocation, reportedAt), reportedAt, [],
            CreateExplorerExperiences(), null, null);

        report.Should().Throw<DomainException>();
        execution.Status.Should().Be(SocialChallengeExecutionStatus.Active);
    }

    [Fact]
    public void Solved_execution_increases_the_total_experience_of_each_participant_by_their_share()
    {
        var challenge = CreatePublishedChallenge(peopleRequired: 2);
        var execution = ActivateAt(challenge, null, WellKnownUsers.Explorer, Now);
        ActivateAt(challenge, execution, WellKnownUsers.SecondExplorer, Now.AddSeconds(5));
        var reportedAt = Now.AddSeconds(10);
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);
        var secondExplorerExperience = new ExplorerExperience(WellKnownUsers.SecondExplorer, 200);

        _play.Report(challenge, execution, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, reportedAt), reportedAt, [],
            [explorerExperience, secondExplorerExperience], null, null);

        explorerExperience.TotalExperience.Should().Be(100 + ExperienceOf(execution, WellKnownUsers.Explorer));
        secondExplorerExperience.TotalExperience.Should().Be(200 + ExperienceOf(execution, WellKnownUsers.SecondExplorer));
    }

    private static int ExperienceOf(SocialChallengeExecution execution, Guid explorerId) =>
        execution.Participants.Single(participant => participant.ExplorerId == explorerId).ExperienceGained!.Value;

    [Fact]
    public void Social_challenge_from_a_chain_cannot_be_started_while_another_challenge_in_its_chain_is_active()
    {
        var thematicChallenge = CreatePublishedThematicChallenge();
        var challenge = CreatePublishedChainChallenge(thematicChallenge);
        var thematicParticipation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        thematicParticipation.Activate(Guid.NewGuid());

        var activation = () => _play.Activate(challenge, null, new ThematicChallengeChain(thematicChallenge, thematicParticipation, []), null, null,
            WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);

        activation.Should().Throw<DomainException>();
    }

    [Fact]
    public void Solved_chain_challenge_records_progress_only_for_the_explorer_who_started_it_and_experience_for_every_participant()
    {
        var thematicChallenge = CreatePublishedThematicChallenge();
        var challenge = CreatePublishedChainChallenge(thematicChallenge);
        Guid[] chain = [challenge.Id, Guid.NewGuid()];
        var starterParticipation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);
        starterParticipation.Activate(challenge.Id);
        var joinerParticipation = new ThematicChallengeParticipation(WellKnownUsers.SecondExplorer, thematicChallenge.Id);
        joinerParticipation.Activate(challenge.Id);
        var execution = _play.Activate(challenge, null, new ThematicChallengeChain(thematicChallenge, starterParticipation, []), null, null, WellKnownUsers.Explorer,
            new Position(ChallengeLocation, Now), Now);
        _play.Activate(challenge, execution, new ThematicChallengeChain(thematicChallenge, joinerParticipation, []), null, null, WellKnownUsers.SecondExplorer,
            new Position(ChallengeLocation, Now.AddSeconds(5)), Now.AddSeconds(5));
        var reportedAt = Now.AddSeconds(10);
        var explorerExperience = new ExplorerExperience(WellKnownUsers.Explorer, 100);
        var secondExplorerExperience = new ExplorerExperience(WellKnownUsers.SecondExplorer, 200);

        _play.Report(challenge, execution, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, reportedAt), reportedAt, [],
            [explorerExperience, secondExplorerExperience], new ThematicChallengeChain(thematicChallenge, starterParticipation, chain), null);

        starterParticipation.SolvedChallengeIds.Should().Equal(challenge.Id);
        joinerParticipation.SolvedChallengeIds.Should().BeEmpty();
        explorerExperience.TotalExperience.Should().Be(100 + ExperienceOf(execution, WellKnownUsers.Explorer));
        secondExplorerExperience.TotalExperience.Should().Be(200 + ExperienceOf(execution, WellKnownUsers.SecondExplorer));
    }

    [Fact]
    public void Starting_a_social_challenge_from_a_chain_makes_it_the_active_challenge_in_the_explorers_participation()
    {
        var thematicChallenge = CreatePublishedThematicChallenge();
        var challenge = CreatePublishedChainChallenge(thematicChallenge);
        var thematicParticipation = new ThematicChallengeParticipation(WellKnownUsers.Explorer, thematicChallenge.Id);

        var execution = _play.Activate(challenge, null, new ThematicChallengeChain(thematicChallenge, thematicParticipation, []), null, null, WellKnownUsers.Explorer,
            new Position(ChallengeLocation, Now), Now);

        thematicParticipation.ActiveChallengeId.Should().Be(challenge.Id);
        execution.StartedBy.Should().Be(WellKnownUsers.Explorer);
    }

    private static SocialChallenge CreateRaceChallenge()
    {
        var challenge = new SocialChallenge("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(2, GatheringRadius), new Completion(0, "Podne je vaše!"), ChallengeLocation, new ChainMembership(ChainKind.Competition, Guid.NewGuid()));
        challenge.PublishWithChain();
        return challenge;
    }

    // Explorer and SecondExplorer in one team, ThirdExplorer and FourthExplorer in the other.
    private static CompetitionRun CreateTeamRun(SocialChallenge challenge)
    {
        var lobby = RaceExamples.TeamLobby(Now, [WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer],
            [WellKnownUsers.ThirdExplorer, WellKnownUsers.FourthExplorer]);
        return RaceExamples.RunOf(lobby, new Race(lobby, [challenge.Id], Now), 500);
    }

    [Fact]
    public void Player_of_another_team_does_not_join_the_execution_of_a_team_in_a_race()
    {
        var challenge = CreateRaceChallenge();
        var run = CreateTeamRun(challenge);
        var execution = _play.Activate(challenge, null, null, run.Lobby.Id, run.Race, WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);

        var activation = () => _play.Activate(challenge, execution, null, run.Lobby.Id, run.Race, WellKnownUsers.ThirdExplorer,
            new Position(ChallengeLocation, Now), Now);

        activation.Should().Throw<DomainException>();
        execution.Participants.Should().ContainSingle(participant => participant.ExplorerId == WellKnownUsers.Explorer);
    }

    [Fact]
    public void Gathered_team_solves_the_challenge_only_for_itself()
    {
        var challenge = CreateRaceChallenge();
        var run = CreateTeamRun(challenge);
        var execution = _play.Activate(challenge, null, null, run.Lobby.Id, run.Race, WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);
        _play.Activate(challenge, execution, null, run.Lobby.Id, run.Race, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, Now), Now);

        _play.Report(challenge, execution, WellKnownUsers.SecondExplorer, new Position(ChallengeLocation, Now), Now, [],
            CreateExplorerExperiences(), null, run);

        execution.TeamId.Should().Be(run.Race.ParticipantOf(WellKnownUsers.Explorer)!.TeamId);
        run.Race.ParticipantOf(WellKnownUsers.Explorer)!.SolvedChallengeIds.Should().Equal(challenge.Id);
        run.Race.ParticipantOf(WellKnownUsers.ThirdExplorer)!.SolvedChallengeIds.Should().BeEmpty();
    }

    [Fact]
    public void Explorer_who_is_competing_cannot_activate_a_challenge_outside_the_race()
    {
        var challenge = CreatePublishedChallenge();
        var race = CreateTeamRun(challenge).Race;

        var activation = () => _play.Activate(challenge, null, null, null, race, WellKnownUsers.Explorer, new Position(ChallengeLocation, Now), Now);

        activation.Should().Throw<DomainException>();
    }
}
