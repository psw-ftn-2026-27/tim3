using Games.Domain.LocationChallenges;
using Games.Domain.QuizParticipations;
using Games.Domain.Races;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.ThematicChallengeParticipations;

namespace Games.Domain.ExplorerExperiences;

// The explorer's XP history and title history are both derived from the solved participations of five
// kinds of aggregates, so the rules that span them live here.
public sealed class ExperienceRecord
{
    // P1, P3: every solving of the explorer in chronological order, including those that awarded 0 XP.
    public IReadOnlyList<ExperienceGain> Gains(
        Guid explorerId,
        IEnumerable<QuizParticipation> quizParticipations,
        IEnumerable<LocationChallengeParticipation> locationChallengeParticipations,
        IEnumerable<SocialChallengeExecution> socialChallengeExecutions,
        IEnumerable<ThematicChallengeParticipation> thematicChallengeParticipations,
        IEnumerable<Race> races)
    {
        var gains = new List<ExperienceGain>();
        AddQuizGains(gains, explorerId, quizParticipations);
        AddLocationChallengeGains(gains, explorerId, locationChallengeParticipations);
        AddSocialChallengeGains(gains, explorerId, socialChallengeExecutions);
        AddThematicChallengeGains(gains, explorerId, thematicChallengeParticipations);
        AddCompetitionGains(gains, explorerId, races);

        return gains.OrderBy(gain => gain.GainedAt).ToList();
    }

    // P2: a solving that awarded 0 XP stays in the record but not in the XP history.
    public IReadOnlyList<ExperienceGain> ExperienceHistory(IReadOnlyList<ExperienceGain> gains) =>
        gains.Where(gain => gain.Experience > 0).ToList();

    // P7: each title is reached at the gain with which the running total first reaches its required XP,
    // so one gain that crosses several thresholds reaches all those titles at once.
    public IReadOnlyList<(Title Title, DateTime ReachedAt)> TitleHistory(IReadOnlyList<ExperienceGain> gains)
    {
        var reached = new List<(Title Title, DateTime ReachedAt)>();
        var runningTotal = 0;
        foreach (var gain in gains)
        {
            runningTotal += gain.Experience;
            while (reached.Count < Title.All.Count && Title.All[reached.Count].RequiredExperience <= runningTotal)
            {
                reached.Add((Title.All[reached.Count], gain.GainedAt));
            }
        }
        return reached;
    }

    private static void AddQuizGains(List<ExperienceGain> gains, Guid explorerId,
        IEnumerable<QuizParticipation> participations)
    {
        foreach (var participation in participations)
        {
            if (participation.ExplorerId == explorerId
                && participation.SolvedAt is { } solvedAt
                && participation.ExperienceGained is { } experience)
            {
                gains.Add(new ExperienceGain(ExperienceSource.Quiz, experience, solvedAt));
            }
        }
    }

    private static void AddLocationChallengeGains(List<ExperienceGain> gains, Guid explorerId,
        IEnumerable<LocationChallengeParticipation> participations)
    {
        foreach (var participation in participations)
        {
            if (participation.ExplorerId == explorerId
                && participation.SolvedAt is { } solvedAt
                && participation.ExperienceGained is { } experience)
            {
                gains.Add(new ExperienceGain(ExperienceSource.LocationChallenge, experience, solvedAt));
            }
        }
    }

    // A social challenge is solved for all its participants at once, so only this explorer's share counts.
    private static void AddSocialChallengeGains(List<ExperienceGain> gains, Guid explorerId,
        IEnumerable<SocialChallengeExecution> executions)
    {
        foreach (var execution in executions)
        {
            if (execution.SolvedAt is not { } solvedAt)
            {
                continue;
            }

            foreach (var participant in execution.Participants)
            {
                if (participant.ExplorerId == explorerId && participant.ExperienceGained is { } experience)
                {
                    gains.Add(new ExperienceGain(ExperienceSource.SocialChallenge, experience, solvedAt));
                }
            }
        }
    }

    // A solved thematic challenge brings the bonus for its whole chain, at the moment its last challenge was solved.
    private static void AddThematicChallengeGains(List<ExperienceGain> gains, Guid explorerId,
        IEnumerable<ThematicChallengeParticipation> participations)
    {
        foreach (var participation in participations)
        {
            if (participation.ExplorerId == explorerId
                && participation.SolvedAt is { } solvedAt
                && participation.ExperienceGained is { } experience)
            {
                gains.Add(new ExperienceGain(ExperienceSource.ThematicChallenge, experience, solvedAt));
            }
        }
    }

    // P14 of racing: a competition brings its XP at the moment the explorer, or their team, finished the chain.
    private static void AddCompetitionGains(List<ExperienceGain> gains, Guid explorerId, IEnumerable<Race> races)
    {
        foreach (var race in races)
        {
            var participant = race.ParticipantOf(explorerId);
            var member = participant?.Members.Single(member => member.ExplorerId == explorerId);
            if (participant?.FinishedAt is { } finishedAt && member?.ExperienceGained is { } experience)
            {
                gains.Add(new ExperienceGain(ExperienceSource.Competition, experience, finishedAt, race.LobbyId));
            }
        }
    }
}
