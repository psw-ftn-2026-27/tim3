namespace Recommendations.Core.UserGraph;

// How many of the people the user follows also follow the candidate.
public sealed record SharedFollows(int Count, int FollowedByUserCount)
{
    // P5: a single shared follow, or a candidate followed by everyone the user follows, would tell
    // the user exactly who follows the candidate, so the number is then not shown.
    public int? VisibleCount => Count <= 1 || Count == FollowedByUserCount ? null : Count;
}
