namespace Exploration.Domain.Tours;

// Ordered from the best to the worst, so the worst reason of an hour decides its quality.
public enum HourQuality
{
    Good,
    Difficult,
    Bad,
    Dangerous
}
