using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Social.Application.ClubManagement;
using Social.Application.ClubMembership;
using Social.Application.ClubRoster;
using Social.Application.Clubs;
using Social.Domain.Clubs;

namespace Social.Infrastructure.Persistence.Clubs;

internal sealed class ClubReadRepository : IClubReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ClubReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<ClubDto>> GetPageAsync(Guid userId, int page, int pageSize)
    {
        var clubs = _dbContext.Clubs
            .OrderByDescending(club => club.Members.Any(member => member.UserId == userId))
            .ThenBy(club => club.Name)
            .ThenBy(club => club.Id);

        var totalCount = await clubs.CountAsync();
        var items = await ProjectToDtos(clubs, userId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<ClubDto>(items, totalCount);
    }

    public Task<bool> ExistsAsync(Guid clubId)
    {
        return _dbContext.Clubs.AnyAsync(club => club.Id == clubId);
    }

    public Task<ClubDetailsRowDto?> GetDetailsAsync(Guid clubId)
    {
        return _dbContext.Clubs
            .Where(club => club.Id == clubId)
            .Select(club => new ClubDetailsRowDto(
                club.Id,
                club.OwnerId,
                club.Name,
                club.Description,
                club.Images,
                club.Members.Select(member => member.UserId).ToList(),
                club.Members
                    .Where(member => member.Role == ClubRole.Moderator)
                    .Select(member => member.UserId)
                    .ToList(),
                club.JoinRequests.Select(request => request.UserId).ToList()))
            .FirstOrDefaultAsync();
    }

    public Task<ClubInvitationsRowDto?> GetInvitationsAsync(Guid clubId)
    {
        return _dbContext.Clubs
            .Where(club => club.Id == clubId)
            .Select(club => new ClubInvitationsRowDto(
                club.OwnerId,
                club.Invitations.Select(invitation => invitation.UserId).ToList()))
            .FirstOrDefaultAsync();
    }

    public Task<List<ReceivedInvitationDto>> GetInvitationsForAsync(Guid userId)
    {
        return _dbContext.Clubs
            .Where(club => club.Invitations.Any(invitation => invitation.UserId == userId))
            .OrderBy(club => club.Name)
            .ThenBy(club => club.Id)
            .Select(club => new ReceivedInvitationDto(club.Id, club.Name))
            .ToListAsync();
    }

    public Task<List<UserClubDto>> GetClubsOfMemberAsync(Guid userId)
    {
        return _dbContext.Clubs
            .Where(club => club.Members.Any(member => member.UserId == userId))
            .OrderBy(club => club.Name)
            .ThenBy(club => club.Id)
            .Select(club => new UserClubDto(
                club.Id,
                club.Name,
                club.Members.Select(member => member.UserId).ToList()))
            .ToListAsync();
    }

    public Task<List<ClubNameDto>> GetNamesAsync(List<Guid> clubIds)
    {
        return _dbContext.Clubs
            .Where(club => clubIds.Contains(club.Id))
            .Select(club => new ClubNameDto(club.Id, club.Name))
            .ToListAsync();
    }

    public Task<List<ClubMembershipDto>> GetAllMembershipsAsync()
    {
        return _dbContext.Clubs
            .SelectMany(club => club.Members, (club, member) => new ClubMembershipDto(club.Id, member.UserId))
            .ToListAsync();
    }

    private static IQueryable<ClubDto> ProjectToDtos(IQueryable<Club> clubs, Guid userId)
    {
        return clubs
            .Select(club => new ClubDto(
                club.Id,
                club.OwnerId,
                club.Name,
                club.Description,
                club.Images,
                club.Members.Any(member => member.UserId == userId)));
    }
}
