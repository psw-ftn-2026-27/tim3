using Social.Application.Profiles;

namespace Social.Application.ProfileEditing;

public sealed class ProfileEditingQueries
{
    private readonly IProfileReadRepository _profileReadRepository;

    public ProfileEditingQueries(IProfileReadRepository profileReadRepository)
    {
        _profileReadRepository = profileReadRepository;
    }

    public Task<MyIdentityDto> GetMyIdentityAsync(Guid userId)
    {
        return _profileReadRepository.GetMyIdentityAsync(userId);
    }
}
