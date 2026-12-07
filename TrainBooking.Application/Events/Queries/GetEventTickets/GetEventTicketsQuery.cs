using MediatR;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Events.Queries.GetEventTickets;

/// <summary>
/// How many tickets of an event are left, as seen by the API copy named <paramref name="ServedBy"/>.
/// </summary>
public sealed record GetEventTicketsQuery(string Code, string ServedBy) : IRequest<Result<EventTicketsResponse>>;

public sealed record EventTicketsResponse(
    string Code,
    string Name,
    int TotalTickets,
    int AvailableTickets,
    string ServedBy,
    DateTime ReadFromDatabaseAtUtc);
