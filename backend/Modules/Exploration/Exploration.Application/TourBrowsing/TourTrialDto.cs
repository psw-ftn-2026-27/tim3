namespace Exploration.Application.TourBrowsing;

// The trial on the tour page: the number of free key points on offer (only for a published tour)
// and the tourist's own trial, with its expiry when they have one.
public sealed record TourTrialDto(int? OfferedFreeKeyPoints, TourTrialState State, DateTime? ExpiresAt);
