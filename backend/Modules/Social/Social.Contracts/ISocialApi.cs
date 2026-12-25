namespace Social.Contracts;

// The only part of Social other modules may see.
public interface ISocialApi
{
    // How many different clubs were active in each range, in the order given. A club is active if its
    // chronicle has an outing or a competition dated in the range. Counts of shorter ranges must not
    // be added up, because a club active in several of them would count more than once.
    Task<List<ActiveClubCount>> GetActiveClubCountsAsync(List<DateRange> ranges);
}
