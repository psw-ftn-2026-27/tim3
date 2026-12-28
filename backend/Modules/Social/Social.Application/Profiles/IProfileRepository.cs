using Social.Domain.Profiles;

namespace Social.Application.Profiles;

public interface IProfileRepository
{
    Task<Profile?> GetByUserIdAsync(Guid userId);
    Task<List<Profile>> GetByUserIdsAsync(List<Guid> userIds);
    Task<Profile?> GetBySentRequestIdAsync(Guid requestId);
    void Add(Profile profile);
}
