namespace Recommendations.Contracts;

// The only part of Recommendations other modules may see. A user appears here as an ID only.
public interface IRecommendationsApi
{
    // People linked to the user through someone they follow or through a club, most links first, at
    // most 50, without those the user dismissed or already follows. The links may be up to one rebuild
    // old, so the asking module checks its own rules (already followed, still in the club) before
    // showing anyone.
    Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId);

    // The dismissed person is never a candidate for this user again. Dismissing twice changes nothing.
    Task DismissUserAsync(Guid userId, Guid dismissedUserId);

    // Tells that follows or club memberships changed and returns at once. It carries no data and may
    // be lost: the links are rebuilt from their owner a few seconds later, and every hour anyway.
    void RequestRefresh();
}
