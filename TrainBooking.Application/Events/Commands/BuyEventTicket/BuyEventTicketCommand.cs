using MediatR;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Events.Commands.BuyEventTicket;

/// <summary>
/// Sells one ticket of an event.
/// </summary>
public sealed record BuyEventTicketCommand(string Code, string ServedBy) : IRequest<Result<BuyEventTicketResponse>>;

public sealed record BuyEventTicketResponse(string Code, int AvailableTicketsInDatabase, string ServedBy);
