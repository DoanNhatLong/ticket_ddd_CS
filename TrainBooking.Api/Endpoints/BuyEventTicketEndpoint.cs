using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Events.Commands.BuyEventTicket;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// Sells one ticket of an event (stale-cache experiment).
/// </summary>
public class BuyEventTicketEndpoint : EndpointWithoutRequest<BuyEventTicketResponse>
{
    private readonly ISender _sender;
    private readonly string _instanceName;

    public BuyEventTicketEndpoint(ISender sender, IConfiguration configuration)
    {
        _sender = sender;
        _instanceName = configuration["Instance:Name"] ?? Environment.MachineName;
    }

    public override void Configure()
    {
        Post("/api/events/{code}/purchases");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _sender.Send(new BuyEventTicketCommand(Route<string>("code")!, _instanceName), ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendAsync(result.Value, StatusCodes.Status201Created, ct);
    }
}
