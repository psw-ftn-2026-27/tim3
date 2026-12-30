using Shared.Domain;
using Social.Application.ClubManagement;
using Social.Application.ClubMembership;
using Social.Application.ClubRoster;

namespace Social.Application.Clubs;

public interface IClubReadRepository
{
    Task<PageResult<ClubDto>> GetPageAsync(Guid userId, int page, int pageSize);
    Task<bool> ExistsAsync(Guid clubId);
    Task<ClubDetailsRowDto?> GetDetailsAsync(Guid clubId);
    Task<ClubInvitationsRowDto?> GetInvitationsAsync(Guid clubId);
    Task<List<ReceivedInvitationDto>> GetInvitationsForAsync(Guid userId);
    Task<List<UserClubDto>> GetClubsOfMemberAsync(Guid userId);
    Task<List<ClubNameDto>> GetNamesAsync(List<Guid> clubIds);
    Task<List<ClubMembershipDto>> GetAllMembershipsAsync();
}
