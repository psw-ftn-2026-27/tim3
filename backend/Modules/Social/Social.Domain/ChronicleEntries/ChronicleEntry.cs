using Shared.Domain;

namespace Social.Domain.ChronicleEntries;

// An outing a club held. The club is referenced by its ID; whether the author may record it and
// whether the participants are members is checked by ChronicleRecording, which sees the club.
// The details check their own rules (title, date, place and description present, at most five photos,
// at least one participant, no date in the future) when they are created.
public sealed class ChronicleEntry : AggregateRoot
{
    public Guid ClubId { get; private set; }
    public Guid AuthorId { get; private set; }
    public ChronicleEntryDetails Details { get; private set; }

    private ChronicleEntry()
    {
        Details = null!;
    }

    public ChronicleEntry(Guid clubId, Guid authorId, ChronicleEntryDetails details)
        : base(Guid.NewGuid())
    {
        ClubId = clubId;
        AuthorId = authorId;
        Details = details;
    }

    public void Update(ChronicleEntryDetails details)
    {
        Details = details;
    }
}
