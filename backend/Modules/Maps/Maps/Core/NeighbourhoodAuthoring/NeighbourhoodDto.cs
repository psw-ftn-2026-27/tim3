namespace Maps.Core.NeighbourhoodAuthoring;

public sealed record NeighbourhoodDto(Guid Id, string Name, List<BoundaryPointDto> Points);
