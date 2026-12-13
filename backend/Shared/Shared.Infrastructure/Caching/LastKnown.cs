namespace Shared.Infrastructure.Caching;

/// <summary>
/// The last answer an external service gave for a key, kept in a cache of last known answers
/// and returned when the service cannot answer. Wrapping the value gives that cache its own
/// type, so it is registered next to the fresh cache for the same key and value.
/// </summary>
public sealed record LastKnown<T>(T Value)
    where T : class;
