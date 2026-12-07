namespace TrainBooking.Domain.Events;

/// <summary>
/// An event with a fixed number of tickets (stale-cache experiment).
/// </summary>
public sealed record TicketedEvent(int Id, string Code, string Name, int TotalTickets, int AvailableTickets);

/// <summary>
/// An event as it was read from the database at <paramref name="ReadFromDatabaseAtUtc"/>.
/// A cached reading keeps that time, which shows how old the numbers are.
/// </summary>
public sealed record TicketedEventReading(TicketedEvent Event, DateTime ReadFromDatabaseAtUtc);
