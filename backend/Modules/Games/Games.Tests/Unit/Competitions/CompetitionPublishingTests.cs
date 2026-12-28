using FluentAssertions;
using Games.Domain.Chains;
using Games.Domain.Competitions;
using Games.Domain.Locations;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.Competitions;

public class CompetitionPublishingTests
{
    private static readonly Location Square = new(45.2551, 19.8451);

    private readonly CompetitionPublishing _publishing = new();

    private static Competition CreateCompetition(CompetitionType type, int? maxTeamSize) =>
        new(new CompetitionDetails("Trka kroz grad", "Ko će pre do cilja?", 500), type, Square,
            new ParticipantLimits(10, maxTeamSize), TimeSpan.FromHours(1));

    [Fact]
    public void Competition_without_challenges_in_its_chain_cannot_be_published()
    {
        var competition = CreateCompetition(CompetitionType.Individual, null);

        var publication = () => _publishing.Publish(competition, [], [], []);

        publication.Should().Throw<DomainException>();
        competition.Status.Should().Be(CompetitionStatus.Draft);
    }

    [Fact]
    public void Competition_with_a_quiz_that_is_not_ready_cannot_be_published()
    {
        var competition = CreateCompetition(CompetitionType.Individual, null);
        var quizWithoutQuestions = new Quiz(WellKnownUsers.Administrator, new QuizDetails("Trg slobode", "Odgovori na pitanja.", 0),
            new ChainMembership(ChainKind.Competition, competition.Id));

        var publication = () => _publishing.Publish(competition, [quizWithoutQuestions], [], []);

        publication.Should().Throw<DomainException>();
    }

    [Fact]
    public void Competition_with_a_social_challenge_that_is_not_ready_cannot_be_published()
    {
        var competition = CreateCompetition(CompetitionType.Team, 4);
        var socialChallengeWithoutLocation = new SocialChallenge("Podne na trgu", new ActivePeriod(new TimeOnly(12, 0), new TimeOnly(13, 0)),
            new Gathering(3, 10), new Completion(0, "Bravo!"), null, new ChainMembership(ChainKind.Competition, competition.Id));

        var publication = () => _publishing.Publish(competition, [], [socialChallengeWithoutLocation], []);

        publication.Should().Throw<DomainException>();
    }
}
