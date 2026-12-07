using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Events;

namespace TrainBooking.Application.Events.Queries.GetEventTickets;

public sealed class GetEventTicketsQueryHandler
    : IRequestHandler<GetEventTicketsQuery, Result<EventTicketsResponse>>
{
    private readonly ITicketedEventRepository _eventRepository;

    public GetEventTicketsQueryHandler(ITicketedEventRepository eventRepository)
    {
        _eventRepository = eventRepository;
    }

    public async Task<Result<EventTicketsResponse>> Handle(
        GetEventTicketsQuery query,
        CancellationToken cancellationToken)
    {
        var reading = await _eventRepository.GetByCodeAsync(query.Code, cancellationToken);
        if (reading is null)
            return TicketedEventErrors.NotFound;

        var found = reading.Event;
        return new EventTicketsResponse(
            found.Code,
            found.Name,
            found.TotalTickets,
            found.AvailableTickets,
            query.ServedBy,
            reading.ReadFromDatabaseAtUtc);
    }
}
