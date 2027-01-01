using Games.Domain.Lobbies;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Races;

// One game of a competition, from its beginning to the final standings. The lobby it grew out of and the
// challenges in the chain are referred to by ID only.
public sealed class Race : AggregateRoot
{
    private readonly List<Guid> _challengeIds = [];
    private readonly List<RaceParticipant> _participants = [];
    // Grows with every change of the race or its participants, so of two changes made at the same time
    // the later one is refused.
    private long _revision;

    public Guid LobbyId { get; private set; }
    public DateTime StartedAt { get; private set; }
    public TimeSpan MaxDuration { get; private set; }
    // Set only when an action closes the race. One closed by the passing of time is recognised by StateAt.
    public DateTime? ClosedAt { get; private set; }
    public IReadOnlyList<Guid> ChallengeIds => _challengeIds;
    public IReadOnlyList<RaceParticipant> Participants => _participants;

    // P3, P4: the first to finish sets a timer of half the time they needed, and from then on only the timer
    // decides the end, even past the longest duration.
    public DateTime EndsAt
    {
        get
        {
            if (ClosedAt is not null)
            {
                return ClosedAt.Value;
            }
            var firstFinishedAt = _participants.FirstOrDefault(participant => participant.Place == 1)?.FinishedAt;
            return firstFinishedAt is null
                ? StartedAt + MaxDuration
                : firstFinishedAt.Value + (firstFinishedAt.Value - StartedAt) / 2;
        }
    }

    private Race() { }

    // The players of a lobby can no longer change once its game has begun, so the race takes them over. In a team
    // competition, a player left without a team does not take part.
    public Race(Lobby lobby, IReadOnlyCollection<Guid> challengeIds, DateTime now) : base(Guid.NewGuid())
    {
        if (!lobby.HasGameBegunAt(now))
        {
            throw new DomainException("The game of this lobby has not begun.");
        }

        LobbyId = lobby.Id;
        StartedAt = lobby.GameStartsAt!.Value;
        MaxDuration = lobby.MaxDuration;
        _challengeIds.AddRange(challengeIds);
        _participants.AddRange(ParticipantsOf(lobby));
    }

    public RaceState StateAt(DateTime now) => now < EndsAt ? RaceState.Playing : RaceState.Closed;

    // P5: whether the explorer is still racing: neither finished nor abandoned, while the race lasts.
    public bool IsCompeting(Guid explorerId, DateTime now)
    {
        return StateAt(now) == RaceState.Playing
            && ParticipantOf(explorerId) is { FinishedAt: null } participant
            && participant.Members.Any(member => member.ExplorerId == explorerId && member.AbandonedAt is null);
    }

    // The player or team the explorer races as, null for an explorer who is not in the race.
    public RaceParticipant? ParticipantOf(Guid explorerId) =>
        _participants.FirstOrDefault(participant => participant.Has(explorerId));

    public void EnsureCanSolve(Guid explorerId, Guid challengeId, DateTime now)
    {
        EnsureCompeting(explorerId, now);
        if (!_challengeIds.Contains(challengeId))
        {
            throw new DomainException("The challenge does not belong to this competition.");
        }
        if (ParticipantOf(explorerId)!.SolvedChallengeIds.Contains(challengeId))
        {
            throw new DomainException("This challenge is already solved.");
        }
    }

    // P1, P2: with the last challenge of the chain solved, the participant finishes in the next free place.
    public void RecordSolved(Guid explorerId, Guid challengeId, DateTime now)
    {
        EnsureCanSolve(explorerId, challengeId, now);

        var participant = ParticipantOf(explorerId)!;
        participant.Solve(challengeId);
        if (_challengeIds.All(participant.SolvedChallengeIds.Contains))
        {
            participant.Finish(now, _participants.Count(other => other.Place is not null) + 1);
            CloseIfNobodyCompetes(now);
        }
        _revision++;
    }

    public void Abandon(Guid explorerId, DateTime now)
    {
        EnsureCompeting(explorerId, now);

        GetMember(explorerId).Abandon(now);
        CloseIfNobodyCompetes(now);
        _revision++;
    }

    // The amount is decided by CompetitionRace, because it depends on the competition.
    public void Award(Guid explorerId, int experienceGained)
    {
        var member = GetMember(explorerId);
        if (ParticipantOf(explorerId)!.FinishedAt is null || member.AbandonedAt is not null)
        {
            throw new DomainException("Only an explorer who finished the competition gains experience.");
        }
        if (member.ExperienceGained is not null)
        {
            throw new DomainException("The experience for this competition is already awarded.");
        }

        member.Award(experienceGained);
        _revision++;
    }

    private void CloseIfNobodyCompetes(DateTime now)
    {
        if (!_participants.Any(participant => participant.IsCompeting))
        {
            ClosedAt = now;
        }
    }

    private void EnsureCompeting(Guid explorerId, DateTime now)
    {
        if (StateAt(now) == RaceState.Closed)
        {
            throw new DomainException("The competition is over.");
        }
        if (!IsCompeting(explorerId, now))
        {
            throw new DomainException("You are not competing in this competition.");
        }
    }

    private RaceMember GetMember(Guid explorerId)
    {
        return ParticipantOf(explorerId)?.Members.Single(member => member.ExplorerId == explorerId)
            ?? throw new DomainException("You are not competing in this competition.");
    }

    private static IEnumerable<RaceParticipant> ParticipantsOf(Lobby lobby)
    {
        if (lobby.Limits.MaxTeamSize is null)
        {
            return lobby.Members.Select(member => new RaceParticipant(null, [member.ExplorerId]));
        }
        return lobby.Teams.Select(team => new RaceParticipant(team.Id,
            lobby.Members.Where(member => member.TeamId == team.Id).Select(member => member.ExplorerId)));
    }
}
