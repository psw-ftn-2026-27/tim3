using Exploration.Application.Tours;

namespace Exploration.Application.TourExecuting;

// HasRecording only marks that the key point has a recording; the recording itself is revealed once
// the key point is reached.
public sealed record NextKeyPointDto(string Name, GeoLocationDto Location, bool IsLocked = false, bool HasRecording = false);
