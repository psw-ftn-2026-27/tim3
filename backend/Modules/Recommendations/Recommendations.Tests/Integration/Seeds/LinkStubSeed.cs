using Shared.Tests;
using Social.Contracts;

namespace Recommendations.Tests.Integration.Seeds;

// Follows and memberships standing in for Social's data. Explorer follows SecondExplorer,
// ThirdExplorer and FourthExplorer. Two of them follow SixthExplorer, who also shares a club with
// Explorer, so SixthExplorer has three links. FifthExplorer has one link, although their ID comes
// first. SeventhExplorer follows FifthExplorer and is linked to Explorer by nothing.
// SecondExplorer follows ThirdExplorer, whom Explorer already follows, so that link gives no candidate.
// From SixthExplorer the follows go on in a line: EighthExplorer, NinthExplorer (three people between
// them and Explorer) and one more person (four people between). No follow leads back to Explorer.
internal static class LinkStubSeed
{
    public static readonly Guid SharedClubId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid PersonBehindNinthExplorerId = Guid.Parse("10000000-0000-0000-0000-000000000002");

    public static readonly UserFollow[] Follows =
    [
        new(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer),
        new(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer),
        new(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer),
        new(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer),
        new(WellKnownUsers.SecondExplorer, WellKnownUsers.SixthExplorer),
        new(WellKnownUsers.ThirdExplorer, WellKnownUsers.SixthExplorer),
        new(WellKnownUsers.FourthExplorer, WellKnownUsers.FifthExplorer),
        new(WellKnownUsers.SeventhExplorer, WellKnownUsers.FifthExplorer),
        new(WellKnownUsers.SixthExplorer, WellKnownUsers.EighthExplorer),
        new(WellKnownUsers.EighthExplorer, WellKnownUsers.NinthExplorer),
        new(WellKnownUsers.NinthExplorer, PersonBehindNinthExplorerId)
    ];

    public static readonly UserClubMembership[] Memberships =
    [
        new(SharedClubId, WellKnownUsers.Explorer),
        new(SharedClubId, WellKnownUsers.SixthExplorer)
    ];
}
