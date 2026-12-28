using Exploration.Application.AudioGuides;

namespace Exploration.Application.AudioGuideAuthoring;

public sealed record AudioGuideKeyPointDto(Guid Id, int Order, string Name, AudioRecordingDto? Recording);
