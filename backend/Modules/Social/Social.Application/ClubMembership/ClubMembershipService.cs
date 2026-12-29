using Notifications.Contracts;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubMembership;

// A command that reaches its save always changed the club (the aggregate throws otherwise), so the
// notification after the save is never a repeat.
public sealed class ClubMembershipService
{
    private const string JoinRequestType = "social.club-join-request";

    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRecommendationsApi _recommendationsApi;
    private readonly INotificationsApi _notificationsApi;

    public ClubMembershipService(
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork,
        IRecommendationsApi recommendationsApi,
        INotificationsApi notificationsApi)
    {
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _recommendationsApi = recommendationsApi;
        _notificationsApi = notificationsApi;
    }

    public async Task RequestToJoinAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);

        club.RequestToJoin(userId);
        await _unitOfWork.SaveChangesAsync();

        foreach (var answererId in club.GetOwnerAndModeratorIds().Where(answererId => answererId != userId))
        {
            await _notificationsApi.SendAsync(answererId, JoinRequestType, "New join request",
                $"Someone asked to join {club.Name}.", $"/social/clubs/{clubId}/members");
        }
    }

    public async Task WithdrawRequestAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);

        club.WithdrawRequest(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AcceptRequestAsync(Guid userId, Guid clubId, Guid requesterId)
    {
        var club = await GetClubAsync(clubId);

        club.AcceptRequest(userId, requesterId);
        await _unitOfWork.SaveChangesAsync();
        _recommendationsApi.RequestRefresh();

        await _notificationsApi.SendAsync(requesterId, JoinRequestType, "Join request accepted",
            $"You are now a member of {club.Name}.", $"/social/clubs/{clubId}");
    }

    public async Task RejectRequestAsync(Guid userId, Guid clubId, Guid requesterId)
    {
        var club = await GetClubAsync(clubId);

        club.RejectRequest(userId, requesterId);
        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(requesterId, JoinRequestType, "Join request declined",
            $"Your request to join {club.Name} was declined.", $"/social/clubs/{clubId}");
    }

    private async Task<Club> GetClubAsync(Guid clubId)
    {
        var club = await _clubRepository.GetByIdAsync(clubId);
        if (club is null)
        {
            throw new NotFoundException($"Club {clubId} does not exist.");
        }
        return club;
    }
}
