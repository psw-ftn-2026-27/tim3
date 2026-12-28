using Social.Application.OutingCalendar;
using Social.Application.OutingPlanning;

namespace Social.Application.Outings;

public interface IOutingReadRepository
{
    Task<OutingAnnouncementRowDto?> GetAnnouncementAsync(Guid outingId);
    // The kind and the text of the puzzles of the given days only.
    Task<List<PuzzleContentRowDto>> GetPuzzleContentsAsync(Guid outingId, List<DateOnly> days);
    Task<string?> GetDestinationAsync(Guid outingId);
}
