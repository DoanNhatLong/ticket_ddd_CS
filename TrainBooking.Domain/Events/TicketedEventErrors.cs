using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Domain.Events;

public static class TicketedEventErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Event.NotFound",
        "No event with that code exists.");

    public static readonly Error SoldOut = Error.Conflict(
        "Event.SoldOut",
        "All tickets of this event have been sold.");
}
