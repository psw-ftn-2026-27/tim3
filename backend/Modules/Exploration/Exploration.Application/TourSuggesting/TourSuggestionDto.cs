using Exploration.Application.Tours;
using Exploration.Domain.Tours;

namespace Exploration.Application.TourSuggesting;

// UserCount is how many users completed this tour next, and only the reason CommonNext has it. Path is
// empty, or holds three tours of which the first is the suggested one.
public sealed record TourSuggestionDto(
    Guid TourId,
    string Name,
    NextTourReason Reason,
    int? UserCount,
    List<TourNameDto> Path);
