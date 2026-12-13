using Shared.Domain.Exceptions;

namespace Exploration.Domain.Reviews;

public sealed record Rating
{
    public const int Lowest = 1;
    public const int Highest = 5;

    public int Value { get; private init; }

    private Rating() { }

    public Rating(int value)
    {
        if (value < Lowest || value > Highest)
        {
            throw new DomainException($"A rating must be between {Lowest} and {Highest}.");
        }

        Value = value;
    }
}
