namespace Exploration.Contracts;

// Difficulty is the name of the tour's difficulty (Easy, Moderate or Hard), so the contract stays on primitives.
public sealed record CompletedTour(Guid TourId, string Name, string Difficulty);
