using Shared.Tests;
using Social.Domain.Clubs;

namespace Social.Tests.Integration.Seeds;

// Hikers and FortressLovers have only their owners as members. In Cyclists, owned by Explorer,
// FourthExplorer is a member and ThirdExplorer's request to join is pending. Runners, owned by
// Explorer, has a pending invitation for ThirdExplorer; Photographers, owned by SecondExplorer,
// has a pending invitation for FourthExplorer. In Historians, owned by SecondExplorer, ThirdExplorer
// is a moderator, FourthExplorer is a regular member and Explorer's request to join is pending.
// In Walkers, owned by Explorer, SecondExplorer is a moderator, ThirdExplorer is a regular member
// and FourthExplorer is a former member, removed by the owner. In Rowers, owned by FifthExplorer,
// SeventhExplorer is a member.
internal static class ClubSeed
{
    public static readonly Club Hikers;
    public static readonly Club FortressLovers;
    public static readonly Club CyclistsWithAMemberAndAPendingRequest;
    public static readonly Club RunnersWithAPendingInvitation;
    public static readonly Club PhotographersWithAPendingInvitation;
    public static readonly Club HistoriansWithAModeratorAMemberAndAPendingRequest;
    public static readonly Club WalkersWithAModeratorAMemberAndAFormerMember;
    public static readonly Club RowersWithAMember;

    static ClubSeed()
    {
        Hikers = new(WellKnownUsers.Explorer, "Planinari", "Klub ljubitelja planinarskih tura po Fruškoj gori.", ["/api/media/images/planinari.jpg"]);

        FortressLovers = new(WellKnownUsers.SecondExplorer, "Ljubitelji tvrđava", "Klub za istraživače starih tvrđava i podzemnih galerija.", ["/api/media/images/tvrdjava.jpg", "/api/media/images/galerija.jpg"]);

        CyclistsWithAMemberAndAPendingRequest = new(WellKnownUsers.Explorer, "Biciklisti Podunavlja", "Klub ljubitelja biciklističkih tura uz Dunav.", ["/api/media/images/biciklisti.jpg"]);
        CyclistsWithAMemberAndAPendingRequest.RequestToJoin(WellKnownUsers.FourthExplorer);
        CyclistsWithAMemberAndAPendingRequest.AcceptRequest(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);
        CyclistsWithAMemberAndAPendingRequest.RequestToJoin(WellKnownUsers.ThirdExplorer);

        RunnersWithAPendingInvitation = new(WellKnownUsers.Explorer, "Trkači Novog Sada", "Klub ljubitelja trčanja kroz parkove i uz kej.", ["/api/media/images/trkaci.jpg"]);
        RunnersWithAPendingInvitation.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);

        PhotographersWithAPendingInvitation = new(WellKnownUsers.SecondExplorer, "Fotografi prirode", "Klub za istraživače koji fotografišu prirodu na turama.", ["/api/media/images/fotografi.jpg"]);
        PhotographersWithAPendingInvitation.Invite(WellKnownUsers.SecondExplorer, WellKnownUsers.FourthExplorer);

        HistoriansWithAModeratorAMemberAndAPendingRequest = new(WellKnownUsers.SecondExplorer, "Istoričari Srema", "Klub za istraživače istorije sremskih sela i manastira.", ["/api/media/images/istoricari.jpg"]);
        HistoriansWithAModeratorAMemberAndAPendingRequest.Invite(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer);
        HistoriansWithAModeratorAMemberAndAPendingRequest.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        HistoriansWithAModeratorAMemberAndAPendingRequest.PromoteToModerator(WellKnownUsers.SecondExplorer, WellKnownUsers.ThirdExplorer);
        HistoriansWithAModeratorAMemberAndAPendingRequest.Invite(WellKnownUsers.SecondExplorer, WellKnownUsers.FourthExplorer);
        HistoriansWithAModeratorAMemberAndAPendingRequest.AcceptInvitation(WellKnownUsers.FourthExplorer);
        HistoriansWithAModeratorAMemberAndAPendingRequest.RequestToJoin(WellKnownUsers.Explorer);

        WalkersWithAModeratorAMemberAndAFormerMember = new(WellKnownUsers.Explorer, "Šetači Petrovaradina", "Klub ljubitelja šetnji kroz Petrovaradinsku tvrđavu i okolinu.", ["/api/media/images/setaci.jpg"]);
        WalkersWithAModeratorAMemberAndAFormerMember.Invite(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.AcceptInvitation(WellKnownUsers.SecondExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.PromoteToModerator(WellKnownUsers.Explorer, WellKnownUsers.SecondExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.Invite(WellKnownUsers.Explorer, WellKnownUsers.ThirdExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.AcceptInvitation(WellKnownUsers.ThirdExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.Invite(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.AcceptInvitation(WellKnownUsers.FourthExplorer);
        WalkersWithAModeratorAMemberAndAFormerMember.RemoveMember(WellKnownUsers.Explorer, WellKnownUsers.FourthExplorer);

        RowersWithAMember = new(WellKnownUsers.FifthExplorer, "Veslači Dunava", "Klub ljubitelja veslanja po Dunavu i kanalima.", ["/api/media/images/veslaci.jpg"]);
        RowersWithAMember.RequestToJoin(WellKnownUsers.SeventhExplorer);
        RowersWithAMember.AcceptRequest(WellKnownUsers.FifthExplorer, WellKnownUsers.SeventhExplorer);
    }

    public static Club[] All =>
    [
        Hikers,
        FortressLovers,
        CyclistsWithAMemberAndAPendingRequest,
        RunnersWithAPendingInvitation,
        PhotographersWithAPendingInvitation,
        HistoriansWithAModeratorAMemberAndAPendingRequest,
        WalkersWithAModeratorAMemberAndAFormerMember,
        RowersWithAMember
    ];
}
