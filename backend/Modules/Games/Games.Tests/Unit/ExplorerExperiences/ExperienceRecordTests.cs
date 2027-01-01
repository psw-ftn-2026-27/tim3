using FluentAssertions;
using Games.Domain.ExplorerExperiences;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Games.Domain.QuizParticipations;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.ThematicChallengeParticipations;
using Games.Domain.Races;
using Games.Tests.Unit.Races;
using Shared.Tests;
using Xunit;

namespace Games.Tests.Unit.ExplorerExperiences;

public class ExperienceRecordTests
{
    private static readonly DateTime QuizSolvedAt = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LocationChallengeSolvedAt = new(2026, 11, 2, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime SocialChallengeStartedAt = new(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ThematicChallengeSolvedAt = new(2026, 11, 4, 10, 0, 0, DateTimeKind.Utc);

    private static QuizParticipation CreateSolvedQuizParticipation(Guid explorerId, int experienceGained)
    {
        var questionId = Guid.NewGuid();
        var participation = new QuizParticipation(Guid.NewGuid(), explorerId);
        participation.StartPass([questionId]);
        participation.Record(questionId, 0, true, QuizSolvedAt);
        participation.Solve(QuizSolvedAt, experienceGained);
        return participation;
    }

    private static LocationChallengeParticipation CreateSolvedLocationChallengeParticipation(Guid explorerId, int experienceGained)
    {
        var location = new Location(45.2551, 19.8451);
        var participation = new LocationChallengeParticipation(explorerId, Guid.NewGuid(), new SearchCircle(location, 90));
        participation.Discover(Guid.NewGuid(), 1, experienceGained, LocationChallengeSolvedAt);
        return participation;
    }

    private static SocialChallengeExecution CreateSolvedSocialChallengeExecution(int challengeExperience,
        IReadOnlyCollection<Guid> rewardedToday, params Guid[] explorerIds)
    {
        var execution = new SocialChallengeExecution(Guid.NewGuid(), explorerIds[0], SocialChallengeStartedAt);
        foreach (var explorerId in explorerIds)
        {
            execution.Join(explorerId, SocialChallengeStartedAt);
        }
        execution.Solve(SocialChallengeStartedAt.AddSeconds(10), challengeExperience, rewardedToday);
        return execution;
    }

    private static ThematicChallengeParticipation CreateSolvedThematicChallengeParticipation(Guid explorerId, int bonus)
    {
        var challengeId = Guid.NewGuid();
        var participation = new ThematicChallengeParticipation(explorerId, Guid.NewGuid());
        participation.Activate(challengeId);
        participation.RecordSolved(challengeId, [challengeId], bonus, ThematicChallengeSolvedAt);
        return participation;
    }

    [Fact]
    public void Record_takes_source_experience_and_time_from_every_kind_of_participation_and_only_the_explorers_share_of_a_social_challenge()
    {
        var record = new ExperienceRecord();
        var quizParticipation = CreateSolvedQuizParticipation(WellKnownUsers.Explorer, 40);
        var locationChallengeParticipation = CreateSolvedLocationChallengeParticipation(WellKnownUsers.Explorer, 150);
        var socialChallengeExecution = CreateSolvedSocialChallengeExecution(200, [], WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        var thematicChallengeParticipation = CreateSolvedThematicChallengeParticipation(WellKnownUsers.Explorer, 300);

        var gains = record.Gains(WellKnownUsers.Explorer, [quizParticipation], [locationChallengeParticipation], [socialChallengeExecution],
            [thematicChallengeParticipation], []);

        gains.Should().Equal(
            new ExperienceGain(ExperienceSource.Quiz, 40, QuizSolvedAt),
            new ExperienceGain(ExperienceSource.LocationChallenge, 150, LocationChallengeSolvedAt),
            new ExperienceGain(ExperienceSource.SocialChallenge, 200, socialChallengeExecution.SolvedAt!.Value),
            new ExperienceGain(ExperienceSource.ThematicChallenge, 300, ThematicChallengeSolvedAt));
    }

    [Fact]
    public void Solving_that_awarded_no_experience_stays_in_the_record_but_not_in_the_experience_history()
    {
        var record = new ExperienceRecord();
        var locationChallengeParticipation = CreateSolvedLocationChallengeParticipation(WellKnownUsers.Explorer, 150);
        var alreadyRewardedToday = CreateSolvedSocialChallengeExecution(200, [WellKnownUsers.Explorer], WellKnownUsers.Explorer);
        var gains = record.Gains(WellKnownUsers.Explorer, [], [locationChallengeParticipation], [alreadyRewardedToday], [], []);

        var experienceHistory = record.ExperienceHistory(gains);

        gains.Should().Contain(new ExperienceGain(ExperienceSource.SocialChallenge, 0, alreadyRewardedToday.SolvedAt!.Value));
        experienceHistory.Should().Equal(new ExperienceGain(ExperienceSource.LocationChallenge, 150, LocationChallengeSolvedAt));
    }

    [Fact]
    public void Gain_that_crosses_several_thresholds_reaches_all_those_titles_at_the_same_time()
    {
        var record = new ExperienceRecord();
        var gains = new List<ExperienceGain>
        {
            new(ExperienceSource.Quiz, 400, QuizSolvedAt),
            new(ExperienceSource.LocationChallenge, 1200, LocationChallengeSolvedAt)
        };

        var titleHistory = record.TitleHistory(gains);

        titleHistory.Select(reached => (reached.Title.Name, reached.ReachedAt)).Should().Equal(
            ("Rookie", QuizSolvedAt),
            ("Wanderer", LocationChallengeSolvedAt),
            ("Explorer", LocationChallengeSolvedAt));
    }

    [Fact]
    public void Finished_competition_is_a_source_of_experience_with_the_lobby_of_its_game()
    {
        var record = new ExperienceRecord();
        var startedAt = new DateTime(2026, 11, 5, 10, 0, 0, DateTimeKind.Utc);
        var challengeId = Guid.NewGuid();
        var lobby = RaceExamples.IndividualLobby(startedAt, WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        var race = new Race(lobby, [challengeId], startedAt);
        race.RecordSolved(WellKnownUsers.Explorer, challengeId, startedAt.AddMinutes(20));
        race.Award(WellKnownUsers.Explorer, 500);

        var gains = record.Gains(WellKnownUsers.Explorer, [], [], [], [], [race]);

        gains.Should().Equal(new ExperienceGain(ExperienceSource.Competition, 500, startedAt.AddMinutes(20), lobby.Id));
    }
}
