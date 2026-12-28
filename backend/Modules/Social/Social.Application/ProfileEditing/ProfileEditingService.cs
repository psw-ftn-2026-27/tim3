using Social.Application.Profiles;
using Social.Domain.Profiles;

namespace Social.Application.ProfileEditing;

public sealed class ProfileEditingService
{
    private readonly IProfileRepository _profileRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ProfileEditingService(IProfileRepository profileRepository, IUnitOfWork unitOfWork)
    {
        _profileRepository = profileRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task UpdateIdentityAsync(Guid userId, UpdateIdentityDto request)
    {
        var profile = await _profileRepository.GetByUserIdAsync(userId);
        if (profile is null)
        {
            profile = new Profile(userId);
            _profileRepository.Add(profile);
        }

        profile.UpdateIdentity(
            request.AvatarUrl,
            new Bio(request.Bio, request.BioVisibility),
            new ReadinessStatus(request.ReadinessStatus, request.ReadinessStatusVisibility),
            request.CompletedToursVisibility,
            request.AchievementsVisibility);

        await _unitOfWork.SaveChangesAsync();
    }
}
