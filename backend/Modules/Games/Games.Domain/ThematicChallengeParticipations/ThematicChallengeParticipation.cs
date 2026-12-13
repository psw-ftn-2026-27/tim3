using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallengeParticipations;

// What one explorer does in one thematic challenge. The thematic challenge and the challenges in its chain
// are referred to by ID only; the XP of each chained challenge stays in that challenge's own participation.
public sealed class ThematicChallengeParticipation : AggregateRoot
{
    private readonly List<Guid> _solvedChallengeIds = [];

    public Guid ExplorerId { get; private set; }
    public Guid ThematicChallengeId { get; private set; }
    public Guid? ActiveChallengeId { get; private set; }
    public IReadOnlyList<Guid> SolvedChallengeIds => _solvedChallengeIds;
    public ThematicChallengeParticipationStatus Status { get; private set; }
    public DateTime? SolvedAt { get; private set; }
    public int? ExperienceGained { get; private set; }

    private ThematicChallengeParticipation() { }

    public ThematicChallengeParticipation(Guid explorerId, Guid thematicChallengeId) : base(Guid.NewGuid())
    {
        ExplorerId = explorerId;
        ThematicChallengeId = thematicChallengeId;
        Status = ThematicChallengeParticipationStatus.InProgress;
    }

    // P2: while one challenge is active, the other unsolved ones are locked. The state is derived from the
    // participation's fields, so a query that reads only those fields asks the same rule; an explorer
    // without a participation has every challenge available.
    public static ChainChallengeState StateOf(Guid challengeId, Guid? activeChallengeId,
        IReadOnlyCollection<Guid> solvedChallengeIds)
    {
        if (solvedChallengeIds.Contains(challengeId))
        {
            return ChainChallengeState.Solved;
        }
        if (activeChallengeId == challengeId)
        {
            return ChainChallengeState.Active;
        }
        return activeChallengeId is null ? ChainChallengeState.Available : ChainChallengeState.Locked;
    }

    // P2: at most one active challenge, and a solved one is not activated again.
    public void Activate(Guid challengeId)
    {
        if (_solvedChallengeIds.Contains(challengeId))
        {
            throw new DomainException("This challenge is already solved.");
        }
        if (ActiveChallengeId is not null)
        {
            throw new DomainException("Another challenge in this thematic challenge is already active.");
        }

        ActiveChallengeId = challengeId;
    }

    // P2, P9: without an active challenge, the unsolved ones are available again.
    public void Deactivate()
    {
        if (ActiveChallengeId is null)
        {
            throw new DomainException("No challenge in this thematic challenge is active.");
        }

        ActiveChallengeId = null;
    }

    // P3, P5: the active challenge is solved, in any order; once every challenge in the chain is solved,
    // the thematic challenge is solved with its bonus, and only once, because nothing is active after that.
    public void RecordSolved(Guid challengeId, IReadOnlyCollection<Guid> chainChallengeIds, int bonus, DateTime time)
    {
        if (ActiveChallengeId != challengeId)
        {
            throw new DomainException("Only the active challenge in this thematic challenge can be solved.");
        }
        if (!chainChallengeIds.Contains(challengeId))
        {
            throw new DomainException("The challenge does not belong to this thematic challenge.");
        }

        _solvedChallengeIds.Add(challengeId);
        ActiveChallengeId = null;

        if (chainChallengeIds.All(_solvedChallengeIds.Contains))
        {
            Status = ThematicChallengeParticipationStatus.Solved;
            SolvedAt = time;
            ExperienceGained = bonus;
        }
    }
}
