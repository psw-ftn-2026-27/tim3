using Shared.Domain;

namespace Games.Domain.Lobbies;

// One explorer in one lobby. Created and changed only through its lobby.
public sealed class LobbyMember : Entity
{
    public Guid ExplorerId { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public Guid? TeamId { get; private set; }

    private LobbyMember() { }

    internal LobbyMember(Guid explorerId, DateTime joinedAt) : base(Guid.NewGuid())
    {
        ExplorerId = explorerId;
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
