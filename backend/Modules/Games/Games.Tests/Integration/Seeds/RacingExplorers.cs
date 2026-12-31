namespace Games.Tests.Integration.Seeds;

// The explorers of the seeded races. An explorer competing in a race cannot play outside it, so the races have their
// own explorers instead of the well-known ones the other seeds use.
internal static class RacingExplorers
{
    // In the race through Apatin.
    public static readonly Guid AlmostFinished = Guid.Parse("00000000-0000-0000-0001-000000000001");
    public static readonly Guid AtTheStart = Guid.Parse("00000000-0000-0000-0001-000000000002");
    public static readonly Guid BeforeLastQuizAnswer = Guid.Parse("00000000-0000-0000-0001-000000000003");
    // In both games of the race through Bečej: the first won the finished one, the second did not finish it.
    public static readonly Guid YesterdaysWinner = Guid.Parse("00000000-0000-0000-0001-000000000004");
    public static readonly Guid YesterdaysLoser = Guid.Parse("00000000-0000-0000-0001-000000000005");
    // In the team race through Kula: two gathered Foxes, and two Owls who abandoned it.
    public static readonly Guid FirstFox = Guid.Parse("00000000-0000-0000-0001-000000000006");
    public static readonly Guid SecondFox = Guid.Parse("00000000-0000-0000-0001-000000000007");
    public static readonly Guid FirstOwl = Guid.Parse("00000000-0000-0000-0001-000000000008");
    public static readonly Guid SecondOwl = Guid.Parse("00000000-0000-0000-0001-000000000009");
}
