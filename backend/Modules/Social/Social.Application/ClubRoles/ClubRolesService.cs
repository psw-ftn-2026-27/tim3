using Notifications.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Application.ClubRoles;

// A command that reaches its save always changed the member's role (the aggregate throws otherwise).
// The owner never promotes or hands the club to themselves, so the member is never the user acting.
public sealed class ClubRolesService
{
    private const string MembershipType = "social.club-membership";

    private readonly IClubRepository _clubRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationsApi _notificationsApi;

    public ClubRolesService(IClubRepository clubRepository, IUnitOfWork unitOfWork, INotificationsApi notificationsApi)
    {
        _clubRepository = clubRepository;
        _unitOfWork = unitOfWork;
        _notificationsApi = notificationsApi;
    }

    public async Task PromoteToModeratorAsync(Guid userId, Guid clubId, Guid memberId)
    {
        var club = await GetClubAsync(clubId);

        club.PromoteToModerator(userId, memberId);
        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(memberId, MembershipType, "You are a moderator",
            $"You are now a moderator of {club.Name}.", $"/social/clubs/{clubId}");
    }

    public async Task TransferOwnershipAsync(Guid userId, Guid clubId, Guid newOwnerId)
    {
        var club = await GetClubAsync(clubId);

        club.TransferOwnership(userId, newOwnerId);
        await _unitOfWork.SaveChangesAsync();

        await _notificationsApi.SendAsync(newOwnerId, MembershipType, "You own a club",
            $"You are now the owner of {club.Name}.", $"/social/clubs/{clubId}");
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
