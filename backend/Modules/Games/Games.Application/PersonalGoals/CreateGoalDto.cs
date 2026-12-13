using Games.Domain.ExplorerExperiences;
using Games.Domain.PersonalGoals;

namespace Games.Application.PersonalGoals;

public sealed record CreateGoalDto(PersonalGoalType Type, ExperienceSource? ChallengeType, int TargetValue, DateTime Deadline);
