using Shared.Domain.Exceptions;

namespace Social.Domain.ChronicleEntries;

// What an entry says about the outing: the title, the date, the place, a short description, the
// photos and the participants. An entry is recorded and edited with the details as a whole.
public sealed record ChronicleEntryDetails
{
    public const int MaxImages = 5;

    // The club meets in Serbia, so "today" for the outing date is the date there, not the UTC date.
    private static readonly TimeZoneInfo SerbianTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");

    public string Title { get; private init; }
    public DateOnly OutingDate { get; private init; }
    public string Place { get; private init; }
    public string Description { get; private init; }
    public List<string> Images { get; private init; }
    public List<Guid> ParticipantIds { get; private init; }

    private ChronicleEntryDetails()
    {
        Title = null!;
        Place = null!;
        Description = null!;
        Images = null!;
        ParticipantIds = null!;
    }

    public ChronicleEntryDetails(string title, DateOnly outingDate, string place, string description,
        List<string>? images, List<Guid>? participantIds)
    {
        // P2: an entry has a title, an outing date, a place and a short description.
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("A chronicle entry requires a title.");
        }
        if (outingDate == default)
        {
            throw new DomainException("A chronicle entry requires the date of the outing.");
        }
        if (string.IsNullOrWhiteSpace(place))
        {
            throw new DomainException("A chronicle entry requires a place.");
        }
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("A chronicle entry requires a description.");
        }
        // P6: the outing date is not in the future, since the chronicle records outings the club has held.
        if (outingDate > TodayInSerbia())
        {
            throw new DomainException("The date of the outing cannot be in the future.");
        }
        // P3: an entry has at most five photos; a request without the list is invalid, not an empty list.
        if (images is null)
        {
            throw new DomainException("A chronicle entry requires a list of images, even an empty one.");
        }
        if (images.Count > MaxImages)
        {
            throw new DomainException($"A chronicle entry can have at most {MaxImages} images.");
        }
        // P4: an entry has at least one participant.
        if (participantIds is null || participantIds.Count < 1)
        {
            throw new DomainException("A chronicle entry requires at least one participant.");
        }

        Title = title;
        OutingDate = outingDate;
        Place = place;
        Description = description;
        Images = images;
        ParticipantIds = participantIds.Distinct().ToList();
    }

    // P3: a copy made with "with" keeps every other field the same. The copy skips the constructor,
    // so "at least one participant" is not checked: that rule holds when the author saves the entry,
    // not when a participant removes themselves, and the last participant may leave the entry empty.
    public ChronicleEntryDetails WithoutParticipant(Guid userId)
    {
        return this with { ParticipantIds = ParticipantIds.Where(participantId => participantId != userId).ToList() };
    }

    public static DateOnly TodayInSerbia()
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, SerbianTime));
    }
}
