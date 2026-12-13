using Social.Domain.Clubs;

namespace Social.Domain.ChronicleEntries;

// The activity rules that need both the club's current members and the club's chronicle.
// Today is passed in, so the last three months do not depend on the clock.
public static class ClubActivityAnalysis
{
    private const int MostActiveMembersShown = 3;

    public static ClubActivityReport Analyze(Club club, List<ChronicleEntry> entries, DateOnly today)
    {
        var recentEntries = InLastThreeMonths(entries, today);

        return new ClubActivityReport(
            entries.Count,
            recentEntries.Count,
            AverageParticipants(entries),
            MostActiveMembers(club, entries),
            BusiestMonth(entries),
            ParticipationShare(club, recentEntries));
    }

    // P2: an outing exactly three months before today still counts.
    private static List<ChronicleEntry> InLastThreeMonths(List<ChronicleEntry> entries, DateOnly today)
    {
        var start = today.AddMonths(-3);
        return entries.Where(entry => entry.Details.OutingDate >= start).ToList();
    }

    // P3: every participant counts, former members too.
    private static double AverageParticipants(List<ChronicleEntry> entries)
    {
        if (entries.Count == 0)
        {
            return 0;
        }
        return entries.Sum(entry => entry.Details.ParticipantIds.Count) / (double)entries.Count;
    }

    // P4: only current members are ranked. Members with the same count come in no particular order.
    private static List<ActiveMember> MostActiveMembers(Club club, List<ChronicleEntry> entries)
    {
        return entries
            .SelectMany(entry => entry.Details.ParticipantIds)
            .Where(club.IsMember)
            .GroupBy(participantId => participantId)
            .Select(participations => new ActiveMember(participations.Key, participations.Count()))
            .OrderByDescending(member => member.Participations)
            .Take(MostActiveMembersShown)
            .ToList();
    }

    // P5: when two months have the same number of outings, the newer one is the busiest.
    private static DateOnly? BusiestMonth(List<ChronicleEntry> entries)
    {
        return entries
            .GroupBy(entry => new DateOnly(entry.Details.OutingDate.Year, entry.Details.OutingDate.Month, 1))
            .OrderByDescending(month => month.Count())
            .ThenByDescending(month => month.Key)
            .Select(month => (DateOnly?)month.Key)
            .FirstOrDefault();
    }

    // P6: the share of current members who took part in at least one recent outing.
    // The owner is always a member, so the club never has zero members.
    private static double ParticipationShare(Club club, List<ChronicleEntry> recentEntries)
    {
        var participatingMembers = club.Members.Count(member =>
            recentEntries.Any(entry => entry.Details.ParticipantIds.Contains(member.UserId)));
        return participatingMembers / (double)club.Members.Count;
    }
}
