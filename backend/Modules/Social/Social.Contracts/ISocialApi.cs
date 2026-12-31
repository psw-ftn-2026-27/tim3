namespace Social.Contracts;

// The only part of Social other modules may see.
public interface ISocialApi
{
    // How many different clubs were active in each range, in the order given. A club is active if its
    // chronicle has an outing or a competition dated in the range. Counts of shorter ranges must not
    // be added up, because a club active in several of them would count more than once.
    Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges);

    // The clubs the user is currently a member of (the owner is a member too). Each club carries its
    // ID, name, and the IDs of all its members, the owner included. Empty when the user is in no club.
    Task<List<UserClub>> GetClubsOfUserAsync(Guid userId);

    // Names of the clubs with these IDs, whoever their members are. Clubs that do not exist are omitted
    // and the order is not guaranteed, so match the names by ClubId.
    Task<List<ClubName>> GetClubNamesAsync(List<Guid> clubIds);

    // Every following between two users. The whole list is returned at once, so it is meant for a
    // background job that copies the links, never for answering a user's request.
    Task<List<UserFollow>> GetAllFollowsAsync();

    // Every membership in every club, the owner's included. For a background job only, as above.
    Task<List<UserClubMembership>> GetAllClubMembershipsAsync();
}
