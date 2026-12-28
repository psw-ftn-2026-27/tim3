namespace Recommendations.Contracts;

// The answer to "whom could this user know": the candidates, possibly none, or the links are not
// available right now. Unavailable links are an answer, not an exception, so the calling module
// never fails only because there is nothing to recommend from.
public sealed record UserCandidateLookup(UserCandidateLookupStatus Status, List<UserCandidate> Candidates)
{
    public static UserCandidateLookup Available(List<UserCandidate> candidates)
    {
        return new UserCandidateLookup(UserCandidateLookupStatus.Available, candidates);
    }

    public static UserCandidateLookup Unavailable()
    {
        return new UserCandidateLookup(UserCandidateLookupStatus.Unavailable, []);
    }
}
