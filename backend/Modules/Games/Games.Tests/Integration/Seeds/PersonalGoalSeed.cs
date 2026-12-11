using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class PersonalGoalSeed
{
    // Before every seeded solving, so the explorer's seeded solvings count towards these goals.
    private static readonly DateTime SetBeforeSolvings = new(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FarFutureDeadline = new(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    // The explorer's active goals have different deadlines, so the order of the active goals can be seen.
    private static readonly DateTime EarliestFutureDeadline = new(2097, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime EarlierFutureDeadline = new(2098, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static readonly PersonalGoal ExplorerCollectingExperience;
    public static readonly PersonalGoal ExplorerSolvingQuizzes;
    public static readonly PersonalGoal ExplorerSolvingLocationChallenges;
    public static readonly PersonalGoal ExplorerFulfilledSolvingASocialChallenge;
    public static readonly PersonalGoal ExplorerExpiredCollectingExperience;
    public static readonly PersonalGoal NinthExplorerFirstActive;
    public static readonly PersonalGoal NinthExplorerSecondActive;
    public static readonly PersonalGoal NinthExplorerThirdActive;
    public static readonly PersonalGoal NinthExplorerFourthActive;
    public static readonly PersonalGoal NinthExplorerFifthActive;

    static PersonalGoalSeed()
    {
        ExplorerCollectingExperience = new(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 100000, FarFutureDeadline, SetBeforeSolvings);
        ExplorerSolvingQuizzes = new(WellKnownUsers.Explorer, PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 5, EarliestFutureDeadline, SetBeforeSolvings);
        ExplorerSolvingLocationChallenges = new(WellKnownUsers.Explorer, PersonalGoalType.SolveChallenges, ExperienceSource.LocationChallenge, 5, EarlierFutureDeadline, SetBeforeSolvings);
        ExplorerFulfilledSolvingASocialChallenge = new(WellKnownUsers.Explorer, PersonalGoalType.SolveChallenges, ExperienceSource.SocialChallenge, 1, FarFutureDeadline, SetBeforeSolvings);
        ExplorerExpiredCollectingExperience = new(WellKnownUsers.Explorer, PersonalGoalType.CollectExperience, null, 100, new DateTime(2026, 10, 15, 10, 0, 0, DateTimeKind.Utc), SetBeforeSolvings);

        NinthExplorerFirstActive = new(WellKnownUsers.NinthExplorer, PersonalGoalType.CollectExperience, null, 1000, FarFutureDeadline, SetBeforeSolvings);
        NinthExplorerSecondActive = new(WellKnownUsers.NinthExplorer, PersonalGoalType.CollectExperience, null, 2000, FarFutureDeadline, SetBeforeSolvings);
        NinthExplorerThirdActive = new(WellKnownUsers.NinthExplorer, PersonalGoalType.SolveChallenges, ExperienceSource.Quiz, 3, FarFutureDeadline, SetBeforeSolvings);
        NinthExplorerFourthActive = new(WellKnownUsers.NinthExplorer, PersonalGoalType.SolveChallenges, ExperienceSource.LocationChallenge, 3, FarFutureDeadline, SetBeforeSolvings);
        NinthExplorerFifthActive = new(WellKnownUsers.NinthExplorer, PersonalGoalType.SolveChallenges, ExperienceSource.SocialChallenge, 3, FarFutureDeadline, SetBeforeSolvings);
    }

    public static PersonalGoal[] All =>
    [
        ExplorerCollectingExperience, ExplorerSolvingQuizzes, ExplorerSolvingLocationChallenges, ExplorerFulfilledSolvingASocialChallenge,
        ExplorerExpiredCollectingExperience, NinthExplorerFirstActive, NinthExplorerSecondActive, NinthExplorerThirdActive,
        NinthExplorerFourthActive, NinthExplorerFifthActive
    ];
}
