namespace Recommendations.Contracts;

// The only part of Recommendations other modules may see. Users and tours
// appear here as IDs only. A user who opted out is never recommended to others and their links do not
// count in what others get, from the moment they opt out. They still get their own recommendations.
public interface IRecommendationsApi
{
    // People linked to the user through someone they follow or through a club, most links first, at
    // most 50, without those the user dismissed or already follows. The links may be up to one rebuild
    // old, so the asking module checks its own rules (already followed, still in the club) before
    // showing anyone.
    Task<UserCandidateLookup> GetUserCandidatesAsync(Guid userId);

    // How the follows lead from the user to the other person, through at most 3 people. Clubs and follows
    // in the opposite direction do not count, and nobody who opted out is on the way or at its end. A
    // direct follow is ignored, because the links may be up to one rebuild old: the asking module checks
    // whether the user already follows the person.
    Task<UserConnectionLookup> GetUserConnectionAsync(Guid userId, Guid otherUserId);

    // The dismissed person is never a candidate for this user again. Dismissing twice changes nothing.
    Task DismissUserAsync(Guid userId, Guid dismissedUserId);

    // Tours the user could take after the given one: those most often completed next, and the most bought
    // ones without those the user dismissed, bought or completed. Each list has the most frequent first
    // and at most 50 tours. The dismissed tours are returned too, because the asking module has candidates
    // of its own. The links may be up to one rebuild old, so that module checks its own rules (published,
    // not bought, not completed) before showing any tour.
    Task<TourCandidateLookup> GetTourCandidatesAsync(Guid userId, Guid completedTourId);

    // Pairs of tours that users often take after the given one, at most 50, most frequent first. Every
    // step was made by at least 3 users, and the three tours are always different.
    Task<TourPathLookup> GetTourPathsAsync(Guid tourId);

    // The dismissed tour stays among the user's dismissed tours. Dismissing twice changes nothing.
    Task DismissTourAsync(Guid userId, Guid tourId);

    // Whether the user opted out of the use of their data for others. Nobody has at first.
    Task<UserRecommendationSettings> GetSettingsAsync(Guid userId);

    // Opting out twice changes nothing.
    Task OptOutAsync(Guid userId);

    // The user's data is used for others again. Opting in without having opted out changes nothing.
    Task OptInAsync(Guid userId);

    // Tells that follows or club memberships changed and returns at once. It carries no data and may
    // be lost: the links are rebuilt from their owner a few seconds later, and every hour anyway.
    void RequestRefresh();
}
