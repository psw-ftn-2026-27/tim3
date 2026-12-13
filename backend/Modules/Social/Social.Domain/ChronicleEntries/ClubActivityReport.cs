namespace Social.Domain.ChronicleEntries;

// How active a club is, as ClubActivityAnalysis counts it from the club and its chronicle.
// Nothing stores the report; it is computed again on every request.
// BusiestMonth is the first day of that month, or null when the club has no entries.
// ParticipationShare is a fraction between 0 and 1, not a percentage.
public sealed record ClubActivityReport(
    int TotalOutings,
    int OutingsInLastThreeMonths,
    double AverageParticipants,
    List<ActiveMember> MostActiveMembers,
    DateOnly? BusiestMonth,
    double ParticipationShare)
{
    public const int MinOutingsForActive = 3;
    public const double MinShareForActive = 0.5;

    // P8: no outing in the last three months makes the club inactive.
    // P7: at least three outings and at least half of the members taking part make it active.
    // P9: anything else is moderately active.
    public ActivityRating Rating
    {
        get
        {
            if (OutingsInLastThreeMonths == 0)
            {
                return ActivityRating.Inactive;
            }
            if (OutingsInLastThreeMonths >= MinOutingsForActive && ParticipationShare >= MinShareForActive)
            {
                return ActivityRating.Active;
            }
            return ActivityRating.ModeratelyActive;
        }
    }
}
