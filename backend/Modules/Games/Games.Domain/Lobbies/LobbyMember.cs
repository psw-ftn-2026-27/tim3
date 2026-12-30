using Shared.Domain;

namespace Games.Domain.Lobbies;

// One explorer in one lobby. Created and changed only through its lobby.
public sealed class LobbyMember : Entity
{
    public Guid ExplorerId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    // P3: the ordinal of this joining among all the lobbies of the explorer. Two lobbies joined at the
    // same time get the same one, and the database keeps only the first.
    public int JoinNumber { get; private set; }
    public Guid? TeamId { get; private set; }

    private LobbyMember() { }

    internal LobbyMember(Guid explorerId, int joinNumber, DateTime joinedAt) : base(Guid.NewGuid())
    {
        ExplorerId = explorerId;
        JoinNumber = joinNumber;
        JoinedAt = joinedAt;
    }

    // P5: a member holds a single team, so entering another one leaves the previous.
    internal void EnterTeam(Guid teamId)
    {
        TeamId = teamId;
    }

    internal void LeaveTeam()
    {
        TeamId = null;
    }
}
