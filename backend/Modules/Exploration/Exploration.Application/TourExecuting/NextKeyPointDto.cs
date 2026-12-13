using Exploration.Application.Tours;

namespace Exploration.Application.TourExecuting;

public sealed record NextKeyPointDto(string Name, GeoLocationDto Location, bool IsLocked = false);
