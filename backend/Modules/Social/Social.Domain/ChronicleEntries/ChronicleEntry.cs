using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Social.Domain.ChronicleEntries;

// An outing a club held. The club is referenced by its ID; whether the author may record it and
// whether the participants are members is checked by ChronicleRecording, which sees the club.
// The details check their own rules (title, date, place and description present, at most five photos,
// at least one participant, no date in the future) when they are created.
// An entry recorded from an outing's wrap-up keeps the outing's ID; an entry recorded by hand has none.
public sealed class ChronicleEntry : AggregateRoot
{
    public Guid ClubId { get; private set; }
    public Guid AuthorId { get; private set; }
    public Guid? OutingId { get; private set; }
    public ChronicleEntryDetails Details { get; private set; }

    private ChronicleEntry()
    {
        Details = null!;
    }

    public ChronicleEntry(Guid clubId, Guid authorId, Guid? outingId, ChronicleEntryDetails details)
        : base(Guid.NewGuid())
    {
        ClubId = clubId;
        AuthorId = authorId;
        OutingId = outingId;
        Details = details;
    }

    public void Update(ChronicleEntryDetails details)
    {
        Details = details;
    }

    // P1: a participant removes only themselves, so the method takes only the signed-in user.
    // P2: removing oneself does not depend on membership, so the club is not asked.
    // P3: the entry stays and only the participant list changes. A user who is not on the entry
    // is told it does not exist, like a user without the right to act on an entry.
    public void RemoveSelf(Guid userId)
    {
        if (!Details.ParticipantIds.Contains(userId))
        {
            throw new NotFoundException($"Chronicle entry {Id} does not exist.");
        }

        Details = Details.WithoutParticipant(userId);
    }
}
