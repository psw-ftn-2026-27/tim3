namespace Maps.Contracts;

// The boundary holds the points in order and closes from the last one to the first.
public sealed record NeighbourhoodArea(Guid Id, string Name, List<MapLocation> Boundary);
