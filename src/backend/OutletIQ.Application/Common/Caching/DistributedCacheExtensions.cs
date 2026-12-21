using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace OutletIQ.Application.Common.Caching;

/// <summary>
/// Cache-aside helper on top of IDistributedCache (Redis in production).
/// Read from cache; on a miss run the factory, store the JSON result with a TTL, and return it.
/// A cache failure (Redis down) must never break the request, so errors fall back to the factory.
/// </summary>
public static class DistributedCacheExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<T> GetOrCreateAsync<T>(
        this IDistributedCache cache,
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken ct = default)
    {
        try
        {
            var cached = await cache.GetStringAsync(key, ct);
            if (cached is not null)
                return JsonSerializer.Deserialize<T>(cached, JsonOptions)!;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Redis unavailable: serve from the database instead of failing.
        }

        var value = await factory(ct);

        try
        {
            await cache.SetStringAsync(key, JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl }, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            // Ignore: caching is an optimisation, not a requirement.
        }

        return value;
    }
}
