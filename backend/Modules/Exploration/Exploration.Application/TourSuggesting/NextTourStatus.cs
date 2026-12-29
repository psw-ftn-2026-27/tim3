namespace Exploration.Application.TourSuggesting;

// Unavailable means that suggestions cannot be made right now. That differs from NoSuggestion, when
// there is no tour to suggest.
public enum NextTourStatus
{
    Suggested,
    NoSuggestion,
    Unavailable
}
