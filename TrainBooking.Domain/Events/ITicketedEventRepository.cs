namespace TrainBooking.Domain.Events;

public interface ITicketedEventRepository
{
    /// <summary>
    /// The event for display. May come from a cache and therefore be out of date.
    /// </summary>
    Task<TicketedEventReading?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sells one ticket in a single atomic statement. Returns the number of tickets left according
    /// to the database, or <c>null</c> when none could be sold.
    /// </summary>
    Task<int?> SellOneTicketAsync(string code, CancellationToken cancellationToken = default);
}
