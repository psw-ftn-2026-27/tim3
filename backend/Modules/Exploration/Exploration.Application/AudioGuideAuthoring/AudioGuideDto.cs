namespace Exploration.Application.AudioGuideAuthoring;

public sealed record AudioGuideDto(bool IsPublished, List<AudioGuideKeyPointDto> KeyPoints);
