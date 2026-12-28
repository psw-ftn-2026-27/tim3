using Shared.Domain.Exceptions;

namespace Games.Domain.Competitions;

// How many can take part in a competition: the largest number of participants, who are players or teams,
// and the largest number of members of one team, null when the participants are players.
public sealed record ParticipantLimits
{
    public const int MinParticipants = 2;
    public const int MinTeamSize = 2;

    public int MaxParticipants { get; private init; }
    public int? MaxTeamSize { get; private init; }

    private ParticipantLimits() { }

    public ParticipantLimits(int maxParticipants, int? maxTeamSize)
    {
        if (maxParticipants < MinParticipants)
        {
            throw new DomainException($"A competition must allow at least {MinParticipants} participants.");
        }
        if (maxTeamSize < MinTeamSize)
        {
            throw new DomainException($"A team competition must allow teams of at least {MinTeamSize} members.");
        }

        MaxParticipants = maxParticipants;
        MaxTeamSize = maxTeamSize;
    }
}
