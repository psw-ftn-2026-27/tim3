using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Lobbies;

// One team in one lobby. Created and changed only through its lobby, whose members say which team they are in.
public sealed class LobbyTeam : Entity
{
    public const int MaxNameLength = 200;

    public string Name { get; private set; }
    public Guid CreatedBy { get; private set; }

    private LobbyTeam()
    {
        Name = null!;
    }

    internal LobbyTeam(string name, Guid createdBy) : base(Guid.NewGuid())
    {
        EnsureValidName(name);

        Name = name;
        CreatedBy = createdBy;
    }

    // P12: only the explorer who made the team renames it.
    internal void Rename(string name, Guid explorerId)
    {
        if (CreatedBy != explorerId)
        {
            throw new DomainException("Only the explorer who made the team can rename it.");
        }
        EnsureValidName(name);

        Name = name;
    }

    private static void EnsureValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A team requires a name.");
        }
        if (name.Length > MaxNameLength)
        {
            throw new DomainException($"The name of a team can have at most {MaxNameLength} characters.");
        }
    }
}
