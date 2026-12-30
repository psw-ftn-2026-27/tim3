using Exploration.Domain.Tours;

namespace Exploration.Application.VisitPlanning;

// Departure is in the local time of the tour's place, without an offset.
public sealed record VisitSlotInputDto(TransportMode Transport, DateTime Departure);
