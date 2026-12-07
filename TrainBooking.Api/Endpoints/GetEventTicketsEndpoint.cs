using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Events.Queries.GetEventTickets;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// Tickets left for an event as this API copy sees them (stale-cache experiment).
/// </summary>
public class GetEventTicketsEndpoint : EndpointWithoutRequest<EventTicketsResponse>
{
    private readonly ISender _sender;
    private readonly string _instanceName;

    public GetEventTicketsEndpoint(ISender sender, IConfiguration configuration)
    {
        _sender = sender;
        _instanceName = configuration["Instance:Name"] ?? Environment.MachineName;
    }

    public override void Configure()
    {
        Get("/api/events/{code}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _sender.Send(new GetEventTicketsQuery(Route<string>("code")!, _instanceName), ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendOkAsync(result.Value, ct);
    }
}
