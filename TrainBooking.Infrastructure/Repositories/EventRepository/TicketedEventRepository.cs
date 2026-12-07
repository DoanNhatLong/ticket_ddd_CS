using Microsoft.EntityFrameworkCore;
using TrainBooking.Domain.Events;
using TrainBooking.Infrastructure.Entity;

namespace TrainBooking.Infrastructure.Repositories.EventRepository;

/// <summary>
/// EF Core implementation of <see cref="ITicketedEventRepository"/>: always reads the database.
/// </summary>
internal sealed class TicketedEventRepository : ITicketedEventRepository
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _clock;

    public TicketedEventRepository(AppDbContext context, TimeProvider clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<TicketedEventReading?> GetByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var record = await _context.TicketedEvents
            .AsNoTracking()
            .SingleOrDefaultAsync(e => e.Code == code, cancellationToken);

        return record is null
            ? null
            : new TicketedEventReading(
                new TicketedEvent(
                    record.Id,
                    record.Code,
                    record.Name,
                    record.TotalTickets,
                    record.AvailableTickets),
                _clock.GetUtcNow().UtcDateTime);
    }

    public async Task<int?> SellOneTicketAsync(string code, CancellationToken cancellationToken = default)
    {
        // Safe under concurrency on purpose: this experiment is about stale reads, not lost updates.
        var sold = await _context.TicketedEvents
            .Where(e => e.Code == code && e.AvailableTickets > 0)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(e => e.AvailableTickets, e => e.AvailableTickets - 1),
                cancellationToken);

        if (sold == 0)
            return null;

        return await _context.TicketedEvents
            .Where(e => e.Code == code)
            .Select(e => e.AvailableTickets)
            .SingleAsync(cancellationToken);
    }
}
