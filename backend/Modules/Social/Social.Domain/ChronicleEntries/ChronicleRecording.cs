using Shared.Domain.Exceptions;
using Social.Domain.Clubs;

namespace Social.Domain.ChronicleEntries;

// The chronicle rules that need both the club and the entry. Like the club's own rules, a user
// without the right to act on an entry is told it does not exist.
public static class ChronicleRecording
{
    // P1, P5
    public static ChronicleEntry Record(Club club, Guid authorId, string title, DateOnly outingDate, string place,
        string description, List<string> images, List<Guid> participantIds)
    {
        if (!club.IsOwnerOrModerator(authorId))
        {
            throw new NotFoundException($"Club {club.Id} does not exist.");
        }
        EnsureMembers(club, participantIds);

        return new ChronicleEntry(club.Id, authorId, title, outingDate, place, description, images, participantIds);
    }

    // P7; P5 only for participants the entry does not list yet, so a former member stays on it.
    public static void Edit(Club club, ChronicleEntry entry, Guid userId, string title, DateOnly outingDate,
        string place, string description, List<string> images, List<Guid> participantIds)
    {
        if (entry.AuthorId != userId || !club.IsOwnerOrModerator(userId))
        {
            throw new NotFoundException($"Chronicle entry {entry.Id} does not exist.");
        }
        EnsureMembers(club, participantIds.Where(participantId => !entry.ParticipantIds.Contains(participantId)));

        entry.Update(title, outingDate, place, description, images, participantIds);
    }

    // P7: the author while they are the owner or a moderator. P8: the owner once the author is neither.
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
