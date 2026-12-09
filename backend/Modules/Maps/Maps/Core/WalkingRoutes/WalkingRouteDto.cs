namespace Maps.Core.WalkingRoutes;

public sealed record WalkingRouteDto(IReadOnlyList<LocationDto> Points, double LengthInKilometres)
{
    // True when the routing service could not answer and this is the route it found earlier.
    public bool IsStale { get; init; }
}
