using Games.Domain.Competitions;
using Games.Domain.Locations;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.Lobbies;

// Gathering for a competition needs the competition (status, gathering location, limits) and lobbies,
// so the rules that span them live here.
public sealed class CompetitionGathering
{
    public const double GatheringRadiusInMetres = 50;

    // P1, P2: opens a lobby for an active competition. The competition's and the explorer's latest lobbies are null
    // when there are none; only the latest can still be open, because a new one is opened after it is over.
    public Lobby Open(Competition competition, IReadOnlyList<SocialChallenge> socialChallenges,
        Lobby? latestOfCompetition, Lobby? latestOpenedByExplorer, Guid explorerId, DateTime now)
    {
        if (competition.Status != CompetitionStatus.Active)
        {
            throw new DomainException("A lobby can be opened only for an active competition.");
        }
        if (latestOfCompetition is not null && latestOfCompetition.StateAt(now) != LobbyState.Closed)
        {
            throw new DomainException("This competition already has a lobby.");
        }
        if (latestOpenedByExplorer?.StateAt(now) is LobbyState.Waiting or LobbyState.Countdown)
        {
            throw new DomainException("You already have an open lobby.");
        }

        return new Lobby(competition.Id, explorerId, competition.Limits, MinTeamSizeOf(competition, socialChallenges),
            competition.MaxDuration, now);
    }

    // P3: the explorer joins only from the gathering location, with a fresh position, and is in one lobby at a time.
    // The latest joined lobby is the last one the explorer is still a member of, null when there is none.
    public void Join(Competition competition, Lobby lobby, Lobby? latestJoinedByExplorer, Guid explorerId,
        Position position, DateTime now)
    {
        if (lobby.CompetitionId != competition.Id)
        {
            throw new DomainException("The lobby belongs to another competition.");
        }
        position.EnsureFresh(now);
        if (position.Location.DistanceTo(competition.GatheringLocation) > GatheringRadiusInMetres)
        {
            throw new DomainException("You are too far from the gathering location.");
        }
        if (latestJoinedByExplorer is not null && latestJoinedByExplorer.Id != lobby.Id
            && latestJoinedByExplorer.StateAt(now) != LobbyState.Closed)
        {
            throw new DomainException("You are already in another lobby.");
        }

        lobby.Join(explorerId, now);
    }

    // P13: retiring the competition closes its lobby, unless the game has begun.
    public void Retire(Competition competition, Lobby? latestOfCompetition, DateTime now)
    {
        competition.Retire();
        latestOfCompetition?.CloseUnstarted(now);
    }

    // The smallest team is the one that can solve the whole chain: the largest number of people
    // required by a social challenge in it.
    private static int? MinTeamSizeOf(Competition competition, IReadOnlyList<SocialChallenge> socialChallenges)
    {
        if (competition.Type == CompetitionType.Individual)
        {
            return null;
        }
        return socialChallenges.Max(socialChallenge => socialChallenge.Gathering.PeopleRequired);
    }
}
