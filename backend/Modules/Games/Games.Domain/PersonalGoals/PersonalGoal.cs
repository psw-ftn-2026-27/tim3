using Games.Domain.ExplorerExperiences;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.PersonalGoals;

// A goal an explorer sets for themselves. Only its definition is stored; progress, fulfilment and status are
// derived from the explorer's gains, so solving a challenge does not have to touch the goal.
// The explorer is referred to by ID only (P12).
public sealed class PersonalGoal : AggregateRoot
{
    public Guid ExplorerId { get; private set; }
    public PersonalGoalType Type { get; private set; }
    public ExperienceSource? ChallengeType { get; private set; }
    public int TargetValue { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime Deadline { get; private set; }

    private PersonalGoal() { }

    // P2, P3, P4
    public PersonalGoal(Guid explorerId, PersonalGoalType type, ExperienceSource? challengeType, int targetValue,
        DateTime deadline, DateTime createdAt) : base(Guid.NewGuid())
    {
        if (targetValue <= 0)
        {
            throw new DomainException("Target value must be greater than 0.");
        }
        if (deadline <= createdAt)
        {
            throw new DomainException("Deadline must be in the future.");
        }
        if (type == PersonalGoalType.SolveChallenges && challengeType is null)
        {
            throw new DomainException("A goal to solve challenges needs a challenge type.");
        }
        if (type == PersonalGoalType.CollectExperience && challengeType is not null)
        {
            throw new DomainException("A goal to collect experience has no challenge type.");
        }

        ExplorerId = explorerId;
        Type = type;
        ChallengeType = challengeType;
        TargetValue = targetValue;
        CreatedAt = createdAt;
        Deadline = deadline;
    }

    // P5, P6, P9: counts only the gains after the goal was set and at the latest at the deadline,
    // including those of 0 XP, and stops at the gain that fulfilled the goal.
    public int Progress(IReadOnlyList<ExperienceGain> gains)
    {
        var progress = 0;
        foreach (var gain in CountedGains(gains))
        {
            progress += ValueOf(gain);
            if (progress >= TargetValue)
            {
                break;
            }
        }
        return progress;
    }

    // P7: the time of the gain with which progress first reached the target value.
    public DateTime? FulfilledAt(IReadOnlyList<ExperienceGain> gains)
    {
        var progress = 0;
        foreach (var gain in CountedGains(gains))
        {
            progress += ValueOf(gain);
            if (progress >= TargetValue)
            {
                return gain.GainedAt;
            }
        }
        return null;
    }

    // P8, P9
    public PersonalGoalStatus StatusAt(IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        if (FulfilledAt(gains) is not null)
        {
            return PersonalGoalStatus.Fulfilled;
        }
        return now > Deadline ? PersonalGoalStatus.Expired : PersonalGoalStatus.Active;
    }

    private IEnumerable<ExperienceGain> CountedGains(IReadOnlyList<ExperienceGain> gains) =>
        gains
            .Where(gain => gain.GainedAt > CreatedAt && gain.GainedAt <= Deadline)
            .Where(gain => Type == PersonalGoalType.CollectExperience || gain.Source == ChallengeType)
            .OrderBy(gain => gain.GainedAt);

    private int ValueOf(ExperienceGain gain) =>
        Type == PersonalGoalType.CollectExperience ? gain.Experience : 1;
}
