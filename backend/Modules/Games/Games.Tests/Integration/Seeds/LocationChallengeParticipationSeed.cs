using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class LocationChallengeParticipationSeed
{
    public static readonly LocationChallengeParticipation ExplorerHalfwayThroughTheFortress;
    public static readonly LocationChallengeParticipation ExplorerSolvedTheOldTown;
    public static readonly LocationChallengeParticipation FourthExplorerStartedTheFortress;
    public static readonly LocationChallengeParticipation SixthExplorerStartedLakeBalaton;
    public static readonly LocationChallengeParticipation EighthExplorerSolvedBudapestBridges;
    public static readonly LocationChallengeParticipation EighthExplorerSolvedLakeBalaton;
    public static readonly LocationChallengeParticipation SixthExplorerSolvedTheFortress;
    public static readonly LocationChallengeParticipation SixthExplorerSolvedTheOldTown;
    public static readonly LocationChallengeParticipation AlmostFinishedStartedTheBoatsInTheApatinRace;
    public static readonly LocationChallengeParticipation YesterdaysWinnerSolvedTheLocks;
    public static readonly LocationChallengeParticipation YesterdaysLoserStartedTheLocks;

    static LocationChallengeParticipationSeed()
    {
        var fortress = LocationChallengeSeed.SecretsOfTheFortress;
        ExplorerHalfwayThroughTheFortress = new(WellKnownUsers.Explorer, fortress.Id, new SearchCircle(fortress.StartLocation, 180));
        ExplorerHalfwayThroughTheFortress.Discover(fortress.HiddenPoints[0].Id, fortress.HiddenPoints.Count, fortress.ExperienceGained, new DateTime(2026, 11, 15, 10, 0, 0, DateTimeKind.Utc));

        var oldTown = LocationChallengeSeed.CornersOfTheOldTown;
        ExplorerSolvedTheOldTown = new(WellKnownUsers.Explorer, oldTown.Id, new SearchCircle(oldTown.StartLocation, 90));
        ExplorerSolvedTheOldTown.Discover(oldTown.HiddenPoints[0].Id, oldTown.HiddenPoints.Count, oldTown.ExperienceGained, new DateTime(2026, 11, 14, 16, 30, 0, DateTimeKind.Utc));

        FourthExplorerStartedTheFortress = new(WellKnownUsers.FourthExplorer, fortress.Id, new SearchCircle(new Location(fortress.StartLocation.Latitude, fortress.StartLocation.Longitude), 180));

        var lakeBalaton = LocationChallengeSeed.HungaryMonthChainLakeBalaton;
        SixthExplorerStartedLakeBalaton = new(WellKnownUsers.SixthExplorer, lakeBalaton.Id, new SearchCircle(new Location(lakeBalaton.StartLocation.Latitude, lakeBalaton.StartLocation.Longitude), 150));

        var budapestBridges = LocationChallengeSeed.HungaryMonthChainBudapestBridges;
        EighthExplorerSolvedBudapestBridges = new(WellKnownUsers.EighthExplorer, budapestBridges.Id, new SearchCircle(new Location(budapestBridges.StartLocation.Latitude, budapestBridges.StartLocation.Longitude), 400));
        EighthExplorerSolvedBudapestBridges.Discover(budapestBridges.HiddenPoints[0].Id, budapestBridges.HiddenPoints.Count, budapestBridges.ExperienceGained, new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc));

        EighthExplorerSolvedLakeBalaton = new(WellKnownUsers.EighthExplorer, lakeBalaton.Id, new SearchCircle(new Location(lakeBalaton.StartLocation.Latitude, lakeBalaton.StartLocation.Longitude), 150));
        EighthExplorerSolvedLakeBalaton.Discover(lakeBalaton.HiddenPoints[0].Id, lakeBalaton.HiddenPoints.Count, lakeBalaton.ExperienceGained, new DateTime(2026, 11, 22, 9, 0, 0, DateTimeKind.Utc));

        SixthExplorerSolvedTheFortress = new(WellKnownUsers.SixthExplorer, fortress.Id, new SearchCircle(new Location(fortress.StartLocation.Latitude, fortress.StartLocation.Longitude), 180));
        SixthExplorerSolvedTheFortress.Discover(fortress.HiddenPoints[0].Id, fortress.HiddenPoints.Count, fortress.ExperienceGained, new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc));
        SixthExplorerSolvedTheFortress.Discover(fortress.HiddenPoints[1].Id, fortress.HiddenPoints.Count, fortress.ExperienceGained, new DateTime(2026, 11, 10, 10, 0, 0, DateTimeKind.Utc));

        SixthExplorerSolvedTheOldTown = new(WellKnownUsers.SixthExplorer, oldTown.Id, new SearchCircle(new Location(oldTown.StartLocation.Latitude, oldTown.StartLocation.Longitude), 90));
        SixthExplorerSolvedTheOldTown.Discover(oldTown.HiddenPoints[0].Id, oldTown.HiddenPoints.Count, oldTown.ExperienceGained, new DateTime(2026, 11, 11, 10, 0, 0, DateTimeKind.Utc));

        var boats = LocationChallengeSeed.ApatinRaceChainHiddenBoats;
        AlmostFinishedStartedTheBoatsInTheApatinRace = new(RacingExplorers.AlmostFinished, boats.Id, new SearchCircle(new Location(boats.StartLocation.Latitude, boats.StartLocation.Longitude), 120), LobbySeed.ApatinLobbyInPlay.Id);

        var locks = LocationChallengeSeed.BecejRaceChainHiddenLocks;
        YesterdaysWinnerSolvedTheLocks = new(RacingExplorers.YesterdaysWinner, locks.Id, new SearchCircle(new Location(locks.StartLocation.Latitude, locks.StartLocation.Longitude), 100), LobbySeed.FinishedBecejLobby.Id);
        YesterdaysWinnerSolvedTheLocks.Discover(locks.HiddenPoints[0].Id, locks.HiddenPoints.Count, locks.ExperienceGained, LobbySeed.FinishedBecejLobby.GameStartsAt!.Value.AddMinutes(10));

        YesterdaysLoserStartedTheLocks = new(RacingExplorers.YesterdaysLoser, locks.Id, new SearchCircle(new Location(locks.StartLocation.Latitude, locks.StartLocation.Longitude), 100), LobbySeed.FinishedBecejLobby.Id);
    }

    public static LocationChallengeParticipation[] All => [ExplorerHalfwayThroughTheFortress, ExplorerSolvedTheOldTown, FourthExplorerStartedTheFortress,
        SixthExplorerSolvedTheFortress, SixthExplorerSolvedTheOldTown, SixthExplorerStartedLakeBalaton, EighthExplorerSolvedBudapestBridges,
        EighthExplorerSolvedLakeBalaton, AlmostFinishedStartedTheBoatsInTheApatinRace, YesterdaysWinnerSolvedTheLocks, YesterdaysLoserStartedTheLocks];
}
