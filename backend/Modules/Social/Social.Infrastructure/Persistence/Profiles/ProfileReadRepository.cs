using Microsoft.EntityFrameworkCore;
using Shared.Domain;
using Social.Application.FollowManagement;
using Social.Application.FollowRequesting;
using Social.Application.ProfileEditing;
using Social.Application.Profiles;
using Social.Domain.Profiles;

namespace Social.Infrastructure.Persistence.Profiles;

internal sealed class ProfileReadRepository : IProfileReadRepository
{
    private readonly SocialDbContext _dbContext;

    public ProfileReadRepository(SocialDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<MyIdentityDto> GetMyIdentityAsync(Guid userId)
    {
        var identity = await _dbContext.Profiles
            .Where(profile => profile.UserId == userId)
            .Select(profile => new MyIdentityDto(
                profile.AvatarUrl,
                profile.Bio.Text,
                profile.Bio.Visibility,
                profile.ReadinessStatus.Text,
                profile.ReadinessStatus.Visibility,
                profile.CompletedToursVisibility,
                profile.AchievementsVisibility))
            .FirstOrDefaultAsync();

        // A user who has not edited their profile yet has no row; the form opens empty and public.
        return identity ?? new MyIdentityDto(
            null, string.Empty, ProfileVisibility.Everyone, string.Empty, ProfileVisibility.Everyone,
            ProfileVisibility.Everyone, ProfileVisibility.Everyone);
    }

    public async Task<PageResult<SentFollowRequestRowDto>> GetSentRequestsAsync(Guid senderId, int page, int pageSize)
    {
        var sent = _dbContext.Profiles
            .Where(profile => profile.UserId == senderId)
            .SelectMany(profile => profile.SentRequests)
            .OrderByDescending(request => request.SentAt)
            .ThenBy(request => request.Id);

        var totalCount = await sent.CountAsync();
        var items = await sent
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(request => new SentFollowRequestRowDto(request.Id, request.RecipientId, request.SentAt, request.Status))
            .ToListAsync();

        return new PageResult<SentFollowRequestRowDto>(items, totalCount);
    }

    public async Task<PageResult<IncomingFollowRequestRowDto>> GetIncomingRequestsAsync(Guid recipientId, int page, int pageSize)
    {
        var incoming = _dbContext.Profiles
            .SelectMany(profile => profile.SentRequests, (profile, request) => new { profile.UserId, Request = request })
            .Where(sent => sent.Request.RecipientId == recipientId && sent.Request.Status == FollowRequestStatus.Pending)
            .OrderByDescending(sent => sent.Request.SentAt)
            .ThenBy(sent => sent.Request.Id);

        var totalCount = await incoming.CountAsync();
        var items = await incoming
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(sent => new IncomingFollowRequestRowDto(sent.Request.Id, sent.UserId, sent.Request.SentAt))
            .ToListAsync();

        return new PageResult<IncomingFollowRequestRowDto>(items, totalCount);
    }

    public async Task<ProfileSummaryDto> GetSummaryAsync(Guid userId)
    {
        var followerCount = await _dbContext.Profiles
            .CountAsync(profile => profile.Following.Contains(userId));
        var followingCount = await _dbContext.Profiles
            .Where(profile => profile.UserId == userId)
            .Select(profile => profile.Following.Count)
            .FirstOrDefaultAsync();

        return new ProfileSummaryDto(followerCount, followingCount);
    }

    public async Task<PageResult<Guid>> GetFollowerIdsAsync(Guid userId, int page, int pageSize)
    {
        var followers = _dbContext.Profiles
            .Where(profile => profile.Following.Contains(userId))
            .Select(profile => profile.UserId)
            .OrderBy(followerId => followerId);

        var totalCount = await followers.CountAsync();
        var items = await followers
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<Guid>(items, totalCount);
    }

    public async Task<PageResult<Guid>> GetFollowingIdsAsync(Guid userId, int page, int pageSize)
    {
        var following = _dbContext.Profiles
            .Where(profile => profile.UserId == userId)
            .SelectMany(profile => profile.Following)
            .OrderBy(followedId => followedId);

        var totalCount = await following.CountAsync();
        var items = await following
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PageResult<Guid>(items, totalCount);
    }

    public Task<List<Guid>> GetFollowingIdsAsync(Guid userId)
    {
        return _dbContext.Profiles
            .Where(profile => profile.UserId == userId)
            .SelectMany(profile => profile.Following)
            .ToListAsync();
    }

    public Task<List<FollowDto>> GetAllFollowsAsync()
    {
        return _dbContext.Profiles
            .SelectMany(profile => profile.Following, (profile, followedId) => new FollowDto(profile.UserId, followedId))
            .ToListAsync();
    }

    // Avatars for a batch of users, so a list of people can show each one's picture.
    // A user who never edited their profile has no row and so no entry here.
    public async Task<Dictionary<Guid, string?>> GetAvatarUrlsAsync(List<Guid> userIds)
    {
        var rows = await _dbContext.Profiles
            .Where(profile => userIds.Contains(profile.UserId) && profile.AvatarUrl != null)
            .Select(profile => new { profile.UserId, profile.AvatarUrl })
            .ToListAsync();

        return rows.ToDictionary(row => row.UserId, row => row.AvatarUrl);
    }
}
