using System.Collections.Concurrent;

namespace Shared.Infrastructure.ExternalServices;

/// <summary>
/// Lets one call per key be in flight at a time: a request that asks for a key while a call
/// for it is still running waits for that call and gets its result, failure included, instead
/// of calling the service again. Nothing is kept once the call ends; keeping answers is the
/// job of a <c>NamedCache</c>. Registered as a singleton, so concurrent requests share it.
/// </summary>
public sealed class SingleFlight<TKey, TResult>
    where TKey : notnull
{
    // Lazy makes sure the call starts once even when two requests add the same key at once.
    private readonly ConcurrentDictionary<TKey, Lazy<Task<TResult>>> _running = new();

    public async Task<TResult> RunOnceAsync(TKey key, Func<Task<TResult>> call)
    {
        var running = _running.GetOrAdd(key, _ => new Lazy<Task<TResult>>(call));
        try
        {
            return await running.Value;
        }
        finally
        {
            // Removes the key only if it still belongs to this call, never a newer one.
            _running.TryRemove(new KeyValuePair<TKey, Lazy<Task<TResult>>>(key, running));
        }
    }
}
