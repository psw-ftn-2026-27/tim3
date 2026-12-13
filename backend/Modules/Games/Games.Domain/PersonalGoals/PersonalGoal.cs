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
    // P5 of editing: the moment of the edit that set the target value to the progress, otherwise null.
    public DateTime? FulfilledByEditAt { get; private set; }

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

    // Editing P1, P2, P3, P4, P5: only an active goal changes, the type and the challenge type never do, and a goal
    // whose new target value equals its progress is fulfilled at the moment of the edit.
    public void Edit(int targetValue, DateTime deadline, IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        EnsureActive(gains, now);
        if (targetValue <= 0)
        {
            throw new DomainException("Target value must be greater than 0.");
        }
        var progress = Progress(gains);
        if (targetValue < progress)
        {
            throw new DomainException("Target value cannot be less than the current progress.");
        }
        if (deadline <= now)
        {
            throw new DomainException("Deadline must be in the future.");
        }

        TargetValue = targetValue;
        Deadline = deadline;
        if (targetValue == progress)
        {
            FulfilledByEditAt = now;
        }
    }

    // Deleting P1: only an active goal is deleted.
    public void EnsureCanBeDeleted(IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        EnsureActive(gains, now);
    }

    // P7: the time of the gain with which progress first reached the target value, or the moment of the edit
    // that set the target value to the progress.
    public DateTime? FulfilledAt(IReadOnlyList<ExperienceGain> gains)
    {
        if (FulfilledByEditAt is not null)
        {
            return FulfilledByEditAt;
        }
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

    private void EnsureActive(IReadOnlyList<ExperienceGain> gains, DateTime now)
    {
        if (StatusAt(gains, now) != PersonalGoalStatus.Active)
        {
            throw new DomainException("Only an active goal can be changed or deleted.");
        }
    }

    private IEnumerable<ExperienceGain> CountedGains(IReadOnlyList<ExperienceGain> gains) =>
        gains
            .Where(gain => gain.GainedAt > CreatedAt && gain.GainedAt <= Deadline)
            .Where(gain => Type == PersonalGoalType.CollectExperience || gain.Source == ChallengeType)
            .OrderBy(gain => gain.GainedAt);

    private int ValueOf(ExperienceGain gain) =>
        Type == PersonalGoalType.CollectExperience ? gain.Experience : 1;
}
