using Social.Application.OutingPlanning;

namespace Social.Application.Outings;

public interface IOutingReadRepository
{
    Task<OutingAnnouncementRowDto?> GetAnnouncementAsync(Guid outingId);
}
