using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed record PersonalGoalDto(
    Guid Id,
    PersonalGoalType Type,
    ExperienceSource? ChallengeType,
    int TargetValue,
    int Progress,
    DateTime CreatedAt,
    DateTime Deadline,
    PersonalGoalStatus Status,
    DateTime? FulfilledAt);
