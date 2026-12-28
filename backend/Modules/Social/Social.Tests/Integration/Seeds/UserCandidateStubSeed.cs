using Recommendations.Contracts;
using Shared.Tests;

namespace Social.Tests.Integration.Seeds;

// Who each user could know, standing in for the graph of Recommendations. Used only by
// FakeRecommendationsApi; a user absent from here has no candidates.
// Explorer gets a person who no longer exists, SecondExplorer (whose request from Explorer is
// pending) and then six people who may be suggested, one more than is shown.
// FourthExplorer gets links from before they left Walkers: Explorer through Cyclists and Walkers,
// SecondExplorer through Walkers alone.
// For ThirdExplorer the graph is not available.
internal static class UserCandidateStubSeed
{
    public static readonly (Guid UserId, UserCandidateLookup Lookup)[] All =
    [
        (WellKnownUsers.Explorer, UserCandidateLookup.Available(
        [
            new UserCandidate(Guid.NewGuid(), true, 8, []),
            new UserCandidate(WellKnownUsers.SecondExplorer, true, 7, []),
            new UserCandidate(WellKnownUsers.NinthExplorer, true, 6, []),
            new UserCandidate(WellKnownUsers.EighthExplorer, true, 5, []),
            new UserCandidate(WellKnownUsers.SeventhExplorer, true, 4, []),
            new UserCandidate(WellKnownUsers.SixthExplorer, true, 3, []),
            new UserCandidate(WellKnownUsers.FifthExplorer, true, 2, []),
            new UserCandidate(WellKnownUsers.ThirdExplorer, true, null, [])
        ])),
        (WellKnownUsers.FourthExplorer, UserCandidateLookup.Available(
        [
            new UserCandidate(WellKnownUsers.Explorer, false, null,
            [
                ClubSeed.CyclistsWithAMemberAndAPendingRequest.Id,
                ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id
            ]),
            new UserCandidate(WellKnownUsers.SecondExplorer, false, null,
                [ClubSeed.WalkersWithAModeratorAMemberAndAFormerMember.Id])
        ])),
        (WellKnownUsers.ThirdExplorer, UserCandidateLookup.Unavailable())
    ];
}
