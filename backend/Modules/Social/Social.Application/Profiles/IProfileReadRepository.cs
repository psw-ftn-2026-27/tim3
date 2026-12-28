using Shared.Domain;
using Social.Application.FollowManagement;
using Social.Application.FollowRequesting;
using Social.Application.ProfileEditing;

namespace Social.Application.Profiles;

public interface IProfileReadRepository
{
    Task<MyIdentityDto> GetMyIdentityAsync(Guid userId);
    Task<PageResult<SentFollowRequestRowDto>> GetSentRequestsAsync(Guid senderId, int page, int pageSize);
    Task<PageResult<IncomingFollowRequestRowDto>> GetIncomingRequestsAsync(Guid recipientId, int page, int pageSize);
    Task<ProfileSummaryDto> GetSummaryAsync(Guid userId);
    Task<PageResult<Guid>> GetFollowerIdsAsync(Guid userId, int page, int pageSize);
    Task<PageResult<Guid>> GetFollowingIdsAsync(Guid userId, int page, int pageSize);
    Task<List<Guid>> GetFollowingIdsAsync(Guid userId);
    Task<List<FollowDto>> GetAllFollowsAsync();
    Task<Dictionary<Guid, string?>> GetAvatarUrlsAsync(List<Guid> userIds);
}
