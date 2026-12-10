namespace Games.Application.ExperienceProgress;

public sealed record ReachedTitleDto(string Name, int RequiredExperience, DateTime ReachedAt);
