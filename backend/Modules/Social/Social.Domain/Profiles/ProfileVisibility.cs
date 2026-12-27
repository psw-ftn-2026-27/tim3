namespace Social.Domain.Profiles;

// P5: each identity segment (bio, readiness status) carries who may see it.
public enum ProfileVisibility
{
    Everyone,
    FollowersOnly
}
