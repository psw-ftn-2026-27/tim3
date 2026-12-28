using Identity.Contracts;
using Notifications.Contracts;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Profiles;
using Social.Domain.Profiles;

namespace Social.Application.FollowRequesting;

public sealed class FollowRequestingService
{
    private const string FollowRequestType = "social.follow-request";
    private const string FollowRequestAcceptedType = "social.follow-request-accepted";

    private readonly IProfileRepository _profileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;
    private readonly IRecommendationsApi _recommendationsApi;
    private readonly INotificationsApi _notificationsApi;

    public FollowRequestingService(
        IProfileRepository profileRepository,
        IUnitOfWork unitOfWork,
        IIdentityApi identityApi,
        IRecommendationsApi recommendationsApi,
        INotificationsApi notificationsApi)
    {
        _profileRepository = profileRepository;
        _unitOfWork = unitOfWork;
        _identityApi = identityApi;
        _recommendationsApi = recommendationsApi;
        _notificationsApi = notificationsApi;
    }

    public async Task SendAsync(Guid userId, SendFollowRequestDto dto)
    {
        if (!await _identityApi.ExistsAsync(dto.RecipientId))
        {
            throw new NotFoundException($"User {dto.RecipientId} does not exist.");
        }

        var sender = await _profileRepository.GetByUserIdAsync(userId);
        if (sender is null)
        {
            sender = new Profile(userId);
            _profileRepository.Add(sender);
        }
        var recipient = await _profileRepository.GetByUserIdAsync(dto.RecipientId) ?? new Profile(dto.RecipientId);

        var requestIsPending = FollowRequestSender.Send(sender, recipient, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();

        // Only a genuine pending request is a "follow request"; when the recipient already follows
        // the sender, it becomes a follow at once (P4) and there is nothing for them to act on.
        if (requestIsPending)
        {
            await _notificationsApi.SendAsync(
                dto.RecipientId, FollowRequestType, "New follow request",
                "Someone sent you a follow request.", "/social/profile");
        }
        else
        {
            // Accepted at once, so a new link exists already; a pending request is not a link yet.
            _recommendationsApi.RequestRefresh();
        }
    }

    public async Task CancelAsync(Guid userId, Guid requestId)
    {
        var sender = await _profileRepository.GetByUserIdAsync(userId);
        if (sender is null)
        {
            throw new NotFoundException($"Follow request {requestId} does not exist.");
        }

        sender.CancelFollowRequest(requestId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AcceptAsync(Guid userId, Guid requestId)
    {
        var sender = await GetSenderAsync(requestId);

        sender.AcceptFollowRequest(requestId, userId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
        _recommendationsApi.RequestRefresh();

        // The accept reached the save, so the request was genuinely answered now (answering again throws).
        await _notificationsApi.SendAsync(
            sender.UserId, FollowRequestAcceptedType, "Follow request accepted",
            "Your follow request was accepted.", $"/social/users/{userId}");
    }

    public async Task RejectAsync(Guid userId, Guid requestId)
    {
        var sender = await GetSenderAsync(requestId);

        sender.RejectFollowRequest(requestId, userId, DateTime.UtcNow);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Profile> GetSenderAsync(Guid requestId)
    {
        var sender = await _profileRepository.GetBySentRequestIdAsync(requestId);
        if (sender is null)
        {
            throw new NotFoundException($"Follow request {requestId} does not exist.");
        }
        return sender;
    }
}
