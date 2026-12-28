using Exploration.Application.AudioGuides;

namespace Exploration.Application.TourExecuting;

// Recording is filled only when the tour's audio guide is published.
public sealed record ReachedKeyPointDto(string Name, string? Secret, DateTime ReachedAt, AudioRecordingDto? Recording = null);
