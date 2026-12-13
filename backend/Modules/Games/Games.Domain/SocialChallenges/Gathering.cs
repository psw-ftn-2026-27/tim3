using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

// How many people a social challenge gathers and how wide the circle they gather in is.
// The two are valid only together, because the circle must be large enough to hold everyone.
public sealed record Gathering
{
    private const int MinimumPeopleRequired = 2;
    private const double MaximumRadius = 50;
    private const double SquareMetersPerPerson = 10;

    public int PeopleRequired { get; private init; }
    public double Radius { get; private init; }

    private Gathering() { }

    public Gathering(int peopleRequired, double radius)
    {
        if (peopleRequired < MinimumPeopleRequired)
        {
            throw new DomainException($"A social challenge requires at least {MinimumPeopleRequired} people.");
        }
        if (radius <= 0 || radius > MaximumRadius)
        {
            throw new DomainException($"A social challenge requires a gathering radius greater than 0 and at most {MaximumRadius} m.");
        }
        if (peopleRequired > MaximumPeopleFor(radius))
        {
            throw new DomainException($"A gathering radius of {radius} m fits at most {MaximumPeopleFor(radius)} people.");
        }

        PeopleRequired = peopleRequired;
        Radius = radius;
    }

    private static int MaximumPeopleFor(double radius)
    {
        return (int)Math.Floor(Math.PI * radius * radius / SquareMetersPerPerson);
    }
}
