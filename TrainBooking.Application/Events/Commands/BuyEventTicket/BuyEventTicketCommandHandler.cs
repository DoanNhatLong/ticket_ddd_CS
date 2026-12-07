using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Events;

namespace TrainBooking.Application.Events.Commands.BuyEventTicket;

public sealed class BuyEventTicketCommandHandler
    : IRequestHandler<BuyEventTicketCommand, Result<BuyEventTicketResponse>>
{
    private readonly ITicketedEventRepository _eventRepository;

    public BuyEventTicketCommandHandler(ITicketedEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }

    public async Task<Result<BuyEventTicketResponse>> Handle(
        BuyEventTicketCommand command,
        CancellationToken cancellationToken)
    {
        var left = await _eventRepository.SellOneTicketAsync(command.Code, cancellationToken);
        if (left is { } availableTickets)
            return new BuyEventTicketResponse(command.Code, availableTickets, command.ServedBy);

        var reading = await _eventRepository.GetByCodeAsync(command.Code, cancellationToken);
        return reading is null ? TicketedEventErrors.NotFound : TicketedEventErrors.SoldOut;
    }
}
