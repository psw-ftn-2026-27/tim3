using Shared.Tests;
using Social.Domain.Profiles;

namespace Social.Tests.Integration.Seeds;

// SecondExplorer deliberately has no profile, so tests can show a recipient without a
// profile and requests to SecondExplorer that live in their senders' profiles.
// ThirdExplorer and FourthExplorer follow each other, and each also follows a user who does
// not follow back, so ThirdExplorer has one follower and two followed users.
// FifthExplorer follows Explorer (who completed Fruška gora) and SecondExplorer (who did not),
// both authors on that tour; ThirdExplorer wrote about it and completed it but is not followed.
// So highlighting can be shown to exclude a followed author who did not complete the tour and a
// completer who is not followed.
internal static class ProfileSeed
{
    public static readonly Profile ExplorerPendingToSecondExplorer;
    public static readonly Profile AdministratorRejectedBySecondExplorerPendingToExplorer;
    public static readonly Profile ThirdExplorerFollowingFourthExplorerAndAnotherUser;
    public static readonly Profile FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack;
    public static readonly Profile FollowingAUserWithoutAProfile;
    public static readonly Profile FifthExplorerFollowingExplorerAndSecondExplorer;
    // SixthExplorer has a filled-in identity, each segment with its own visibility (including the
    // two earned segments with different levels), so a read of the owner's identity can be shown
    // returning the stored text and every per-segment level.
    public static readonly Profile SixthExplorerWithAFilledIdentity;

    // FourthExplorer follows this user, who does not follow back. A request from this user to
    // FourthExplorer is therefore accepted at once (P4), which must not be a "follow request".
    public static readonly Guid UserFollowedByFourthExplorer = Guid.NewGuid();

    static ProfileSeed()
    {
        ExplorerPendingToSecondExplorer = new(WellKnownUsers.Explorer);
        ExplorerPendingToSecondExplorer.SendFollowRequest(WellKnownUsers.SecondExplorer, false, DateTime.UtcNow);

        AdministratorRejectedBySecondExplorerPendingToExplorer = new(WellKnownUsers.Administrator);
        AdministratorRejectedBySecondExplorerPendingToExplorer.SendFollowRequest(WellKnownUsers.SecondExplorer, false, DateTime.UtcNow);
        AdministratorRejectedBySecondExplorerPendingToExplorer.RejectFollowRequest(
            AdministratorRejectedBySecondExplorerPendingToExplorer.SentRequests[0].Id, WellKnownUsers.SecondExplorer, DateTime.UtcNow);
        AdministratorRejectedBySecondExplorerPendingToExplorer.SendFollowRequest(WellKnownUsers.Explorer, false, DateTime.UtcNow);

        ThirdExplorerFollowingFourthExplorerAndAnotherUser = new(WellKnownUsers.ThirdExplorer);
        ThirdExplorerFollowingFourthExplorerAndAnotherUser.SendFollowRequest(WellKnownUsers.FourthExplorer, true, DateTime.UtcNow);
        ThirdExplorerFollowingFourthExplorerAndAnotherUser.SendFollowRequest(Guid.NewGuid(), true, DateTime.UtcNow);

        FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack = new(WellKnownUsers.FourthExplorer);
        FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack.SendFollowRequest(WellKnownUsers.ThirdExplorer, true, DateTime.UtcNow);
        FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack.SendFollowRequest(UserFollowedByFourthExplorer, true, DateTime.UtcNow);
        // FourthExplorer is one of the users that exists in Identity and carries a filled identity
        // with a mixed visibility: an "everyone" bio and a "followers only" readiness status, so a
        // viewer who does not follow them sees the bio but not the status.
        // FourthExplorer's earned segments have mixed visibility too: completed tours are public, but
        // achievements are followers-only, so a viewer who does not follow them sees the tours (seeded
        // in CompletedTourStubSeed) but not the achievements.
        FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack.UpdateIdentity(
            "/api/media/images/fourth.jpg",
            new Bio("Istražujem skrivene staze.", ProfileVisibility.Everyone),
            new ReadinessStatus("Spreman za dugu turu.", ProfileVisibility.FollowersOnly),
            ProfileVisibility.Everyone,
            ProfileVisibility.FollowersOnly);

        FollowingAUserWithoutAProfile = new(Guid.NewGuid());
        FollowingAUserWithoutAProfile.SendFollowRequest(Guid.NewGuid(), true, DateTime.UtcNow);

        FifthExplorerFollowingExplorerAndSecondExplorer = new(WellKnownUsers.FifthExplorer);
        FifthExplorerFollowingExplorerAndSecondExplorer.SendFollowRequest(WellKnownUsers.Explorer, true, DateTime.UtcNow);
        FifthExplorerFollowingExplorerAndSecondExplorer.SendFollowRequest(WellKnownUsers.SecondExplorer, true, DateTime.UtcNow);

        SixthExplorerWithAFilledIdentity = new(WellKnownUsers.SixthExplorer);
        SixthExplorerWithAFilledIdentity.UpdateIdentity(
            "/api/media/images/sixth.jpg",
            new Bio("Planinar i vodič.", ProfileVisibility.Everyone),
            new ReadinessStatus("Spreman za vikend turu.", ProfileVisibility.FollowersOnly),
            ProfileVisibility.Everyone,
            ProfileVisibility.FollowersOnly);
    }

    public static Profile[] All =>
    [
        ExplorerPendingToSecondExplorer,
        AdministratorRejectedBySecondExplorerPendingToExplorer,
        ThirdExplorerFollowingFourthExplorerAndAnotherUser,
        FourthExplorerFollowingThirdExplorerAndAUserWhoDoesNotFollowBack,
        FollowingAUserWithoutAProfile,
        FifthExplorerFollowingExplorerAndSecondExplorer,
        SixthExplorerWithAFilledIdentity
    ];
}
