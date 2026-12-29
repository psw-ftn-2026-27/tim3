using Identity.Contracts;
using Recommendations.Contracts;
using Social.Application.Clubs;
using Social.Application.Profiles;
using Social.Domain.Profiles;

namespace Social.Application.FollowSuggesting;

public sealed class FollowSuggestingQueries
{
    private const int MaxSuggestions = 5;

    private readonly IRecommendationsApi _recommendationsApi;
    private readonly IProfileRepository _profileRepository;
    private readonly IProfileReadRepository _profileReadRepository;
    private readonly IClubReadRepository _clubReadRepository;
    private readonly IIdentityApi _identityApi;

    public FollowSuggestingQueries(
        IRecommendationsApi recommendationsApi,
        IProfileRepository profileRepository,
        IProfileReadRepository profileReadRepository,
        IClubReadRepository clubReadRepository,
        IIdentityApi identityApi)
    {
        _recommendationsApi = recommendationsApi;
        _profileRepository = profileRepository;
        _profileReadRepository = profileReadRepository;
        _clubReadRepository = clubReadRepository;
        _identityApi = identityApi;
    }

    // The candidates come from links that may be a little old, most links first. Everything that
    // must hold at this moment (P3, P9) is checked here against Social's and Identity's own data.
    public async Task<FollowSuggestionsDto> GetSuggestionsAsync(Guid userId)
    {
        var lookup = await _recommendationsApi.GetUserCandidatesAsync(userId);
        if (lookup.Status == UserCandidateLookupStatus.Unavailable)
        {
            return new FollowSuggestionsDto(false, []);
        }

        var allowedIds = await GetAllowedIdsAsync(userId, lookup.Candidates.Select(candidate => candidate.UserId).ToList());
        var names = (await _identityApi.GetDisplayNamesAsync(allowedIds))
            .ToDictionary(name => name.UserId, name => name.DisplayName);
        var avatars = await _profileReadRepository.GetAvatarUrlsAsync(allowedIds);
        var clubs = await _clubReadRepository.GetClubsOfMemberAsync(userId);

        var suggestions = lookup.Candidates
            .Where(candidate => names.ContainsKey(candidate.UserId))
            .Select(candidate => new FollowSuggestionDto(
                candidate.UserId,
                names[candidate.UserId],
                avatars.GetValueOrDefault(candidate.UserId),
                candidate.HasSharedFollows,
                candidate.SharedFollowCount,
                GetSharedClubNames(candidate, clubs)))
            .Where(suggestion => suggestion.HasSharedFollows || suggestion.SharedClubNames.Count > 0)
            .Take(MaxSuggestions)
            .ToList();
        return new FollowSuggestionsDto(true, suggestions);
    }

    private async Task<List<Guid>> GetAllowedIdsAsync(Guid userId, List<Guid> candidateIds)
    {
        var profile = await _profileRepository.GetByUserIdAsync(userId) ?? new Profile(userId);
        var candidateProfiles = (await _profileRepository.GetByUserIdsAsync(candidateIds))
            .ToDictionary(candidate => candidate.UserId);
        var now = DateTime.UtcNow;

        return candidateIds
            .Where(id => FollowSuggestionRule.CanSuggest(
                profile, candidateProfiles.GetValueOrDefault(id) ?? new Profile(id), now))
            .ToList();
    }

    // P9: a club is a reason only while both the user and the candidate are its members.
    private static List<string> GetSharedClubNames(UserCandidate candidate, List<UserClubDto> clubsOfUser)
    {
        return clubsOfUser
            .Where(club => candidate.SharedClubIds.Contains(club.ClubId) && club.MemberIds.Contains(candidate.UserId))
            .Select(club => club.Name)
            .ToList();
    }
}
