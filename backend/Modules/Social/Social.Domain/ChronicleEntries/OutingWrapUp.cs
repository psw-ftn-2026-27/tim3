using Shared.Domain.Exceptions;
using Social.Domain.Clubs;
using Social.Domain.Outings;

namespace Social.Domain.ChronicleEntries;

// The wrap-up rules that need the club, the outing and the chronicle entry recorded from it, if there
// is one. Like the other outing rules, a user without the right to act on an outing is told it does
// not exist. "Today" is the date in Serbia and is passed in by the caller.
public static class OutingWrapUp
{
    // P10, P11: an outing awaits its wrap-up from its departure day, unless it was cancelled or an
    // entry was already recorded from it. A deleted entry makes the outing await its wrap-up again.
    public static bool AwaitsWrapUp(Outing outing, ChronicleEntry? existingEntry, DateOnly today)
    {
        return outing.CanBeWrappedUpOn(today) && existingEntry is null;
    }

    // P1: any owner or moderator records the attendance, not only the organizer.
    // P2: only from the departure day, and never for a cancelled outing.
    // P10: at most one entry is recorded from an outing.
    // P9: the entry carries the outing's title, departure date and destination as the place, the
    // description and the members marked as present, without photos; P8 and the chronicle rules are
    // checked by ChronicleRecording.
    public static ChronicleEntry Record(AttendanceRecorder recorder, List<Guid>? participantIds, string description,
        DateOnly today)
    {
        var outing = recorder.Outing;
        EnsureOwnerOrModerator(recorder.Club, outing, recorder.UserId);
        if (!outing.CanBeWrappedUpOn(today))
        {
            throw new DomainException("This outing cannot be wrapped up: it was cancelled or its departure day has not come yet.");
        }
        if (!AwaitsWrapUp(outing, recorder.ExistingEntry, today))
        {
            throw new DomainException("This outing is already in the chronicle.");
        }

        var details = new ChronicleEntryDetails(outing.Details.Title, outing.Details.DepartureDate, outing.Details.Destination,
            description, [], participantIds, new EntryKindAndPlacement(EntryKind.Outing, null));
        return ChronicleRecording.Record(recorder.Club, recorder.UserId, outing.Id, details);
    }

    // P1, P2: only an owner or a moderator sees the statistics, from the departure day of an outing
    // that was not cancelled. A cancelled outing and an outing whose departure day has not come are
    // told apart, so the user knows why.
    public static void EnsureCanBeSeenBy(Club club, Outing outing, Guid userId, DateOnly today)
    {
        EnsureOwnerOrModerator(club, outing, userId);
        if (outing.IsCancelled)
        {
            throw new DomainException("This outing was cancelled.");
        }
        if (!outing.CanBeWrappedUpOn(today))
        {
            throw new DomainException("The wrap-up of this outing is not available before its departure day.");
        }
    }

    private static void EnsureOwnerOrModerator(Club club, Outing outing, Guid userId)
    {
        if (!club.IsOwnerOrModerator(userId))
        {
            throw new NotFoundException($"Outing {outing.Id} does not exist.");
        }
    }
}
