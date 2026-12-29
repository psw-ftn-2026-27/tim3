using Identity.Contracts;
using Notifications.Contracts;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubRoster;

// A command that reaches its save always changed the club (the aggregate throws otherwise). The owner
// cannot invite or remove themselves, so the user told is never the user acting.
public sealed class ClubRosterService
{
    private const string InvitationType = "social.club-invitation";
    private const string MembershipType = "social.club-membership";

    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityApi _identityApi;
    private readonly IRecommendationsApi _recommendationsApi;
    private readonly INotificationsApi _notificationsApi;

    public ClubRosterService(
        IClubRepository clubRepository,
        IUnitOfWork unitOfWork,
        IIdentityApi identityApi,
        IRecommendationsApi recommendationsApi,
        INotificationsApi notificationsApi)
    {
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _identityApi = identityApi;
        _recommendationsApi = recommendationsApi;
        _notificationsApi = notificationsApi;
    }

    public async Task InviteAsync(Guid userId, Guid clubId, Guid inviteeId)
    {
        if (!await _identityApi.ExistsAsync(inviteeId))
        {
            throw new NotFoundException($"User {inviteeId} does not exist.");
        }
        var club = await GetClubAsync(clubId);

        club.Invite(userId, inviteeId);
        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(inviteeId, InvitationType, "Club invitation",
            $"You were invited to join {club.Name}.", $"/social/clubs/{clubId}");
    }

    public async Task WithdrawInvitationAsync(Guid userId, Guid clubId, Guid inviteeId)
    {
        var club = await GetClubAsync(clubId);

        club.WithdrawInvitation(userId, inviteeId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AcceptInvitationAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);

        club.AcceptInvitation(userId);
        await _unitOfWork.SaveChangesAsync();
        _recommendationsApi.RequestRefresh();
    }

    public async Task DeclineInvitationAsync(Guid userId, Guid clubId)
    {
        var club = await GetClubAsync(clubId);

        club.DeclineInvitation(userId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveMemberAsync(Guid userId, Guid clubId, Guid memberId)
    {
        var club = await GetClubAsync(clubId);

        club.RemoveMember(userId, memberId);
        await _unitOfWork.SaveChangesAsync();
        _recommendationsApi.RequestRefresh();

        await _notificationsApi.SendAsync(memberId, MembershipType, "Removed from a club",
            $"You were removed from {club.Name}.", $"/social/clubs/{clubId}");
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
