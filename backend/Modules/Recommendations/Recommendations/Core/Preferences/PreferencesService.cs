using Recommendations.Contracts;

namespace Recommendations.Core.Preferences;

public sealed class PreferencesService
{
    private readonly IRecommendationPreferencesRepository _preferencesRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PreferencesService(
        IRecommendationPreferencesRepository preferencesRepository,
        IUnitOfWork unitOfWork)
    {
        _preferencesRepository = preferencesRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<UserRecommendationSettings> GetSettingsAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId)
            ?? new RecommendationPreferences(userId);

        return new UserRecommendationSettings(preferences.HasOptedOut);
    }

    public async Task DismissUserAsync(Guid userId, Guid dismissedUserId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.DismissUser(dismissedUserId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DismissTourAsync(Guid userId, Guid tourId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.DismissTour(tourId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task OptOutAsync(Guid userId)
    {
        var preferences = await GetOrAddPreferencesAsync(userId);

        preferences.OptOut();
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task OptInAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            // A user without a record has not opted out, so there is nothing to save.
            return;
        }

        preferences.OptIn();
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<RecommendationPreferences> GetOrAddPreferencesAsync(Guid userId)
    {
        var preferences = await _preferencesRepository.GetByUserIdAsync(userId);
        if (preferences is null)
        {
            preferences = new RecommendationPreferences(userId);
            _preferencesRepository.Add(preferences);
        }
        return preferences;
    }
}
