using System.Globalization;
using Shared.Domain.Exceptions;
using Social.Domain.Clubs;

namespace Social.Domain.Outings;

// The outing rules that need the club and the club's other outings. Like the club's own rules, a
// user without the right to act on an outing is told it does not exist.
public static class OutingScheduling
{
    // P1: only the owner or a moderator schedules an outing.
    // P6: a club has at most one scheduled outing, whoever scheduled it. The caller passes every outing
    // of the club departing today or later, because a later one may be cancelled while an earlier one
    // is still scheduled.
    // P7: the rejection names the departure date of the outing already scheduled.
    public static Outing Schedule(Club club, IEnumerable<Outing> upcomingOutings, Guid organizerId,
        OutingDetails details, List<OutingParcel>? parcels, DateOnly today)
    {
        if (!club.IsOwnerOrModerator(organizerId))
        {
            throw new NotFoundException($"Club {club.Id} does not exist.");
        }
        var scheduledOuting = upcomingOutings.FirstOrDefault(outing => outing.IsScheduledOn(today));
        if (scheduledOuting is not null)
        {
            var departureDate = scheduledOuting.Details.DepartureDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            throw new DomainException($"The club already has an outing scheduled for {departureDate}.");
        }

        return new Outing(club.Id, organizerId, details, parcels, today);
    }

    // P1: any owner or moderator cancels the outing, not only the one who scheduled it.
    public static void Cancel(Club club, Outing outing, Guid userId, DateOnly today)
    {
        if (!club.IsOwnerOrModerator(userId))
        {
            throw new NotFoundException($"Outing {outing.Id} does not exist.");
        }

        outing.Cancel(today);
    }
}
