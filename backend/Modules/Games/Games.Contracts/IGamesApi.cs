namespace Games.Contracts;

// The only part of Games other modules may see.
public interface IGamesApi
{
    // Solved challenges of the whole platform by day, both dates included. Days without one are omitted.
    Task<List<DailySolvedChallenges>> GetDailySolvedChallengesAsync(DateOnly from, DateOnly to);
}
