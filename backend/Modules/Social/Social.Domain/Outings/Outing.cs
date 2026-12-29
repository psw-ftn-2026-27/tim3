using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.Outings;

// An outing to a hidden place that a club schedules. The club and the organizer are referenced by
// their IDs; whether the organizer may schedule or cancel it, and whether the club already has a
// scheduled outing, is checked by OutingScheduling, which sees the club and its other outings.
// "Today" is the date in Serbia and is passed in by the caller, so the date rules can be tested.
public sealed class Outing : AggregateRoot
{
    public const int MinDaysAhead = 3;
    public const int MaxDaysAhead = 7;

    public Guid ClubId { get; private set; }
    public Guid OrganizerId { get; private set; }
    public OutingDetails Details { get; private set; }
    private readonly List<OutingParcel> _parcels = [];
    public IReadOnlyList<OutingParcel> Parcels => _parcels;
    public bool IsCancelled { get; private set; }

    private Outing()
    {
        Details = null!;
    }

    public Outing(Guid clubId, Guid organizerId, OutingDetails details, List<OutingParcel>? parcels, DateOnly today)
        : base(Guid.NewGuid())
    {
        // The details check their own rules when they are created.
        if (details is null)
        {
            throw new DomainException("An outing requires its details.");
        }
        EnsureDepartureDate(details.DepartureDate, today);

        ClubId = clubId;
        OrganizerId = organizerId;
        Details = details;
        _parcels.AddRange(RequireParcels(parcels, details.DepartureDate, today));
    }

    // P8: an outing is cancelled only before its departure day.
    public void Cancel(DateOnly today)
    {
        if (!CanBeCancelledOn(today))
        {
            throw new DomainException("An outing can be cancelled only before its departure day.");
        }

        IsCancelled = true;
    }

    // P8: the rule behind Cancel, also asked by the announcement query.
    public bool CanBeCancelledOn(DateOnly today)
    {
        return !IsCancelled && today < Details.DepartureDate;
    }

    // P6: an outing is scheduled from scheduling until the end of its departure day, unless it was cancelled.
    public bool IsScheduledOn(DateOnly today)
    {
        return !IsCancelled && today <= Details.DepartureDate;
    }

    // P3 of the parcel calendar: the parcel of a past day or of today is unlocked, a future one is
    // locked, and a day without a parcel (before scheduling, or from the departure day) has none to unlock.
    public bool IsParcelUnlockedOn(DateOnly day, DateOnly today)
    {
        return day <= today && _parcels.Any(parcel => parcel.Day == day);
    }

    // P10 of the parcel calendar: answers are accepted until the end of the day before departure,
    // and never for a cancelled outing.
    public bool AcceptsAnswersOn(DateOnly today)
    {
        return !IsCancelled && today < Details.DepartureDate;
    }

    // P9 of the parcel calendar: the destination is revealed on the departure day, unless the outing was cancelled.
    public bool IsDestinationRevealedOn(DateOnly today)
    {
        return !IsCancelled && today >= Details.DepartureDate;
    }

    // P2 of the outing wrap-up: the statistics and the attendance are available from the departure day,
    // and never for a cancelled outing.
    public bool CanBeWrappedUpOn(DateOnly today)
    {
        return !IsCancelled && today >= Details.DepartureDate;
    }

    // P3: the departure date is from three to seven days after today.
    private static void EnsureDepartureDate(DateOnly departureDate, DateOnly today)
    {
        var daysAhead = departureDate.DayNumber - today.DayNumber;
        if (daysAhead < MinDaysAhead || daysAhead > MaxDaysAhead)
        {
            throw new DomainException($"The departure date must be from {MinDaysAhead} to {MaxDaysAhead} days after today.");
        }
    }

    // P4: one parcel for each day from today (included) to the departure day (not included).
    private static List<OutingParcel> RequireParcels(List<OutingParcel>? parcels, DateOnly departureDate, DateOnly today)
    {
        var expectedDays = Enumerable.Range(0, departureDate.DayNumber - today.DayNumber)
            .Select(offset => today.AddDays(offset))
            .ToList();
        var orderedParcels = (parcels ?? []).OrderBy(parcel => parcel.Day).ToList();
        if (!orderedParcels.Select(parcel => parcel.Day).SequenceEqual(expectedDays))
        {
            throw new DomainException("An outing requires exactly one gift for each day from today until the departure day.");
        }
        return orderedParcels;
    }
}
