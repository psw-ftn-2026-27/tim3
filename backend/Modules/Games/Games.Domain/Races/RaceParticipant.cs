using Shared.Domain;

namespace Games.Domain.Races;

// A player or a team in a race. Created and changed only through its race. The team is referred to by ID only
// and stays in the lobby with its name.
public sealed class RaceParticipant : Entity
{
    private readonly List<RaceMember> _members = [];
    private readonly List<Guid> _solvedChallengeIds = [];

    // Null when the participant is a single player.
    public Guid? TeamId { get; private set; }
    public DateTime? FinishedAt { get; private set; }
    public int? Place { get; private set; }
    public IReadOnlyList<RaceMember> Members => _members;
    public IReadOnlyList<Guid> SolvedChallengeIds => _solvedChallengeIds;

    // P5: a team is out only when all its members have left.
    internal bool IsCompeting => FinishedAt is null && _members.Any(member => member.AbandonedAt is null);

    private RaceParticipant() { }

    internal RaceParticipant(Guid? teamId, IEnumerable<Guid> explorerIds) : base(Guid.NewGuid())
    {
        TeamId = teamId;
        _members.AddRange(explorerIds.Select(explorerId => new RaceMember(explorerId)));
    }

    internal bool Has(Guid explorerId) => _members.Any(member => member.ExplorerId == explorerId);

    // P1: whatever one member solves is solved for the whole team.
    internal void Solve(Guid challengeId)
    {
        _solvedChallengeIds.Add(challengeId);
    }

    internal void Finish(DateTime now, int place)
    {
        FinishedAt = now;
        Place = place;
    }
}
