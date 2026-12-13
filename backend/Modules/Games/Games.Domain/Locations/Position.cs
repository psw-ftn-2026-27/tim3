using Shared.Domain.Exceptions;

namespace Games.Domain.Locations;

// Where an explorer reported being and when. Playing a quiz or a social challenge trusts a position
// only while it is fresh.
public sealed record Position
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

    public Location Location { get; }
    public DateTime SetAt { get; }

    public Position(Location location, DateTime setAt)
    {
        Location = location;
        SetAt = setAt;
    }

    public void EnsureFresh(DateTime now)
    {
        if (now - SetAt > MaxAge)
        {
            throw new DomainException("Please update your location.");
        }
    }
}
