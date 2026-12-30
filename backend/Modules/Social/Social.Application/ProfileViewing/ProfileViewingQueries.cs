using Exploration.Contracts;
using Games.Contracts;
using Identity.Contracts;
using Recommendations.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Profiles;
using Social.Domain.Profiles;

namespace Social.Application.ProfileViewing;

public sealed class ProfileViewingQueries
{
    private readonly IProfileRepository _profileRepository;
    private readonly IProfileReadRepository _profileReadRepository;
    private readonly IIdentityApi _identityApi;
    private readonly IExplorationApi _explorationApi;
    private readonly IGamesApi _gamesApi;
    private readonly IRecommendationsApi _recommendationsApi;

    public ProfileViewingQueries(
        IProfileRepository profileRepository,
        IProfileReadRepository profileReadRepository,
        IIdentityApi identityApi,
        IExplorationApi explorationApi,
        IGamesApi gamesApi,
        IRecommendationsApi recommendationsApi)
    {
        _profileRepository = profileRepository;
        _profileReadRepository = profileReadRepository;
        _identityApi = identityApi;
        _explorationApi = explorationApi;
        _gamesApi = gamesApi;
        _recommendationsApi = recommendationsApi;
    }

    public async Task<ViewedProfileDto> GetProfileAsync(Guid targetUserId, Guid viewerId)
    {
        // P6: a profile is only shown for a user who exists.
        if (!await _identityApi.ExistsAsync(targetUserId))
        {
            throw new NotFoundException($"User {targetUserId} does not exist.");
        }

        var displayName = await GetDisplayNameAsync(targetUserId);
        var summary = await _profileReadRepository.GetSummaryAsync(targetUserId);
        var viewerProfile = await _profileRepository.GetByUserIdAsync(viewerId) ?? new Profile(viewerId);
        var relation = RelationDto.From(viewerProfile.RelationTo(targetUserId, DateTime.UtcNow));

        var profile = await _profileRepository.GetByUserIdAsync(targetUserId);
        if (profile is null)
        {
            // P5: an existing user without a profile shows the basic identity, no segments.
            return new ViewedProfileDto(
                targetUserId, displayName, null, null, null,
                summary.FollowerCount, summary.FollowingCount, null, null, relation);
        }

        var isFollower = viewerProfile.Follows(targetUserId);

        var visible = profile.IdentityVisibleTo(viewerId, isFollower);
        var earned = profile.EarnedVisibleTo(viewerId, isFollower);

        // The earned data lives in other modules and comes through their contracts by UserId; the
        // profile only decides whether each segment is shown. A hidden segment stays null; a visible
        // one with no data is present but empty (P4). The contracts are in-process synchronous calls,
        // so there is no "unavailable" state to degrade for (P5), and no try/catch is written.
        var completedTours = earned.ShowCompletedTours
            ? await GetCompletedToursAsync(targetUserId)
            : null;
        var achievements = earned.ShowAchievements
            ? await GetAchievementsAsync(targetUserId)
            : null;

        return new ViewedProfileDto(
            targetUserId,
            displayName,
            profile.AvatarUrl,
            visible.Bio?.Text,
            visible.ReadinessStatus?.Text,
            summary.FollowerCount,
            summary.FollowingCount,
            completedTours,
            achievements,
            relation);
    }

    // The links may be a little old, so whether the viewer already follows the person is checked here
    // against Social's own data. An unavailable graph also means there is nothing to show (P5).
    public async Task<ConnectionDto> GetConnectionAsync(Guid targetUserId, Guid viewerId)
    {
        var viewerProfile = await _profileRepository.GetByUserIdAsync(viewerId) ?? new Profile(viewerId);
        var relation = viewerProfile.RelationTo(targetUserId, DateTime.UtcNow);
        if (relation.Kind is RelationKind.Self or RelationKind.Following)
        {
            return new ConnectionDto(ConnectionKind.None, null);
        }

        var lookup = await _recommendationsApi.GetUserConnectionAsync(viewerId, targetUserId);
        return new ConnectionDto(ToKind(lookup.Status), lookup.SharedFollowCount);
    }

    private static ConnectionKind ToKind(UserConnectionLookupStatus status)
    {
        return status switch
        {
            UserConnectionLookupStatus.SharedFollows => ConnectionKind.SharedFollows,
            UserConnectionLookupStatus.Distant => ConnectionKind.Distant,
            _ => ConnectionKind.None
        };
    }

    private async Task<IReadOnlyList<CompletedTourDto>> GetCompletedToursAsync(Guid userId)
    {
        var tours = await _explorationApi.GetCompletedToursAsync(userId);
        return tours.Select(tour => new CompletedTourDto(tour.Name, tour.Difficulty)).ToList();
    }

    private async Task<AchievementsDto> GetAchievementsAsync(Guid userId)
    {
        var achievements = await _gamesApi.GetExplorerAchievementsAsync(userId);
        return new AchievementsDto(achievements.CurrentTitle, achievements.TotalExperience, achievements.EarnedTitles);
    }

    private async Task<string> GetDisplayNameAsync(Guid userId)
    {
        var names = await _identityApi.GetDisplayNamesAsync([userId]);
        return names.FirstOrDefault(name => name.UserId == userId)?.DisplayName ?? "";
    }
}
