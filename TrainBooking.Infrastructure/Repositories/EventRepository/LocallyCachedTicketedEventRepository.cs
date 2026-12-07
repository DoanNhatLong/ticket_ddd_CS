using Microsoft.Extensions.Caching.Memory;
using TrainBooking.Domain.Events;

namespace TrainBooking.Infrastructure.Repositories.EventRepository;

/// <summary>
/// STALE CACHE EXPERIMENT, deliberately wrong for more than one API copy: readings are kept in this
/// process's own memory. A sale clears only the memory of the copy that handled it, so the other
/// copy keeps showing the old number until its entry expires.
/// </summary>
internal sealed class LocallyCachedTicketedEventRepository : ITicketedEventRepository
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);

    private readonly ITicketedEventRepository _inner;
    private readonly IMemoryCache _cache;

    public LocallyCachedTicketedEventRepository(ITicketedEventRepository inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<TicketedEventReading?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(Key(code), out TicketedEventReading? cached))
            return cached;

        var reading = await _inner.GetByCodeAsync(code, cancellationToken);
        if (reading is not null)
            _cache.Set(Key(code), reading, CacheDuration);

        return reading;
    }

    public async Task<int?> SellOneTicketAsync(string code, CancellationToken cancellationToken = default)
    {
        var left = await _inner.SellOneTicketAsync(code, cancellationToken);

        // Only this process's cache: the other API copies do not hear about the sale.
        _cache.Remove(Key(code));

        return left;
    }

    private static string Key(string code) => "ticketed-event:" + code.ToUpperInvariant();
}
