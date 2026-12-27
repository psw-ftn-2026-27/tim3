using Identity.Contracts;
using Shared.Domain.Exceptions;
using Social.Application.Profiles;

namespace Social.Application.ProfileViewing;

public sealed class ProfileViewingQueries
{
    private readonly IProfileRepository _profileRepository;
    private readonly IIdentityApi _identityApi;

    public ProfileViewingQueries(IProfileRepository profileRepository, IIdentityApi identityApi)
    {
        _profileRepository = profileRepository;
        _identityApi = identityApi;
    }

    public async Task<ViewedProfileDto> GetProfileAsync(Guid targetUserId, Guid viewerId)
    {
        // P6: a profile is only shown for a user who exists.
        if (!await _identityApi.ExistsAsync(targetUserId))
        {
            throw new NotFoundException($"User {targetUserId} does not exist.");
        }

        var displayName = await GetDisplayNameAsync(targetUserId);

        var profile = await _profileRepository.GetByUserIdAsync(targetUserId);
        if (profile is null)
        {
            // P5: an existing user without a profile shows the basic identity, no segments.
            return new ViewedProfileDto(targetUserId, displayName, null, null, null);
        }

        var viewerProfile = await _profileRepository.GetByUserIdAsync(viewerId);
        var isFollower = viewerProfile?.Follows(targetUserId) ?? false;

        var visible = profile.IdentityVisibleTo(viewerId, isFollower);
        return new ViewedProfileDto(
            targetUserId,
            displayName,
            profile.AvatarUrl,
            visible.Bio?.Text,
            visible.ReadinessStatus?.Text);
    }

    private async Task<string> GetDisplayNameAsync(Guid userId)
    {
        var names = await _identityApi.GetDisplayNamesAsync([userId]);
        return names.FirstOrDefault(name => name.UserId == userId)?.DisplayName ?? "";
    }
}
