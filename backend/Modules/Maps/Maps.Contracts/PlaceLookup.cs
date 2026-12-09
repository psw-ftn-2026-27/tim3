namespace Maps.Contracts;

// The answer to "which place is at these coordinates": a place, no place there, or the
// geocoding service is unavailable right now. An unavailable service is an answer, not an
// exception, so the calling module never fails only because a place name is missing.
public sealed record PlaceLookup(PlaceLookupStatus Status, Place? Place)
{
    public static PlaceLookup Found(Place place)
    {
        return new PlaceLookup(PlaceLookupStatus.Found, place);
    }

    public static PlaceLookup NoPlace()
    {
        return new PlaceLookup(PlaceLookupStatus.NoPlace, null);
    }

    public static PlaceLookup Unavailable()
    {
        return new PlaceLookup(PlaceLookupStatus.Unavailable, null);
    }
}
