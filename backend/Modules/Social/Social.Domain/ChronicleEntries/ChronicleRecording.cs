using Shared.Domain.Exceptions;
using Social.Domain.Clubs;

namespace Social.Domain.ChronicleEntries;

// The chronicle rules that need both the club and the entry. Like the club's own rules, a user
// without the right to act on an entry is told it does not exist.
public static class ChronicleRecording
{
    // P1: only the owner or a moderator records an outing.
    // P5: every participant is a member of the club when they are added.
    // The outing is given when the entry is recorded from an outing's wrap-up, and null otherwise.
    public static ChronicleEntry Record(Club club, Guid authorId, Guid? outingId, ChronicleEntryDetails details)
    {
        if (!club.IsOwnerOrModerator(authorId))
        {
            throw new NotFoundException($"Club {club.Id} does not exist.");
        }
        EnsureMembers(club, details.ParticipantIds);

        return new ChronicleEntry(club.Id, authorId, outingId, details);
    }

    // P7: only the author edits the entry, and only while they are the owner or a moderator.
    // P5: membership is checked only for newly added participants, so a former member stays on the entry.
    public static void Edit(Club club, ChronicleEntry entry, Guid userId, ChronicleEntryDetails details)
    {
        if (entry.AuthorId != userId || !club.IsOwnerOrModerator(userId))
        {
            throw new NotFoundException($"Chronicle entry {entry.Id} does not exist.");
        }
        EnsureMembers(club, details.ParticipantIds.Where(participantId => !entry.Details.ParticipantIds.Contains(participantId)));

        entry.Update(details);
    }

    // P7: the author deletes the entry while they are the owner or a moderator.
    // P8: the owner deletes the entry once its author is neither the owner nor a moderator.
    public static void EnsureCanBeDeletedBy(Club club, ChronicleEntry entry, Guid userId)
    {
        var authorHasRole = club.IsOwnerOrModerator(entry.AuthorId);
        var isAuthorWithRole = entry.AuthorId == userId && authorHasRole;
        var isOwnerOfRolelessAuthorsEntry = club.OwnerId == userId && !authorHasRole;
        if (!isAuthorWithRole && !isOwnerOfRolelessAuthorsEntry)
        {
            throw new NotFoundException($"Chronicle entry {entry.Id} does not exist.");
        }
    }

    private static void EnsureMembers(Club club, IEnumerable<Guid> participantIds)
    {
        if (participantIds.Any(participantId => !club.IsMember(participantId)))
        {
            throw new DomainException("Every participant must be a member of the club.");
        }
    }
}
