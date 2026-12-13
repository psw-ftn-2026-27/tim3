namespace Games.Application.ExperienceProgress;

public sealed record ExperienceProgressDto(
    int TotalExperience,
    TitleDto CurrentTitle,
    TitleDto? NextTitle,
    int? ExperienceToNextTitle,
    List<ReachedTitleDto> TitleHistory);
