using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.ChronicleEntries;

// An outing a club held. The club is referenced by its ID; whether the author may record it and
// whether the participants are members is checked by ChronicleRecording, which sees the club.
public sealed class ChronicleEntry : AggregateRoot
{
    private const int MaxImages = 5;

    public Guid ClubId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; }
    public DateOnly OutingDate { get; private set; }
    public string Place { get; private set; }
    public string Description { get; private set; }
    public List<string> Images { get; private set; }
    public List<Guid> ParticipantIds { get; private set; }

    private ChronicleEntry()
    {
        Title = null!;
        Place = null!;
        Description = null!;
        Images = null!;
        ParticipantIds = null!;
    }

    public ChronicleEntry(Guid clubId, Guid authorId, string title, DateOnly outingDate, string place,
        string description, List<string> images, List<Guid> participantIds)
        : base(Guid.NewGuid())
    {
        EnsureValid(title, outingDate, place, description, images, participantIds);

        ClubId = clubId;
        AuthorId = authorId;
        Title = title;
        OutingDate = outingDate;
        Place = place;
        Description = description;
        Images = images;
        ParticipantIds = participantIds.Distinct().ToList();
    }

    public void Update(string title, DateOnly outingDate, string place, string description,
        List<string> images, List<Guid> participantIds)
    {
        EnsureValid(title, outingDate, place, description, images, participantIds);

        Title = title;
        OutingDate = outingDate;
        Place = place;
        Description = description;
        Images = images;
        ParticipantIds = participantIds.Distinct().ToList();
    }

    private static void EnsureValid(string title, DateOnly outingDate, string place, string description,
        List<string> images, List<Guid> participantIds)
    {
        // P2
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
        // P6: the chronicle records outings the club has held.
        if (outingDate > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new DomainException("The date of the outing cannot be in the future.");
        }
        // P3
        if (images.Count > MaxImages)
        {
            throw new DomainException($"A chronicle entry can have at most {MaxImages} images.");
        }
        // P4
        if (participantIds.Count < 1)
        {
            throw new DomainException("A chronicle entry requires at least one participant.");
        }
    }
}
