namespace Social.Tests.Integration.Seeds;

internal static class SocialSeed
{
    public static object[] All => [.. BlogSeed.All, .. ClubSeed.All, .. ChronicleSeed.All, .. OutingSeed.All, .. OutingParticipationSeed.All, .. ProfileSeed.All];
}
