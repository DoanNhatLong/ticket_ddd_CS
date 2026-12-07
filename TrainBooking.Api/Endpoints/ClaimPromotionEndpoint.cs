using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Promotions.Commands.ClaimPromotion;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// Claims one unit of a promotion for the calling customer (concurrency experiment).
/// </summary>
public class ClaimPromotionEndpoint : EndpointWithoutRequest<ClaimPromotionResponse>
{
    private readonly ISender _sender;
    private readonly string _instanceName;

    public ClaimPromotionEndpoint(ISender sender, IConfiguration configuration)
    {
        _sender = sender;
        _instanceName = configuration["Instance:Name"] ?? Environment.MachineName;
    }

    public override void Configure()
    {
        Post("/api/promotions/{code}/claims");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var command = new ClaimPromotionCommand(
            CustomerHeader.Read(HttpContext),
            Route<string>("code")!,
            _instanceName);
        var result = await _sender.Send(command, ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendAsync(result.Value, StatusCodes.Status201Created, ct);
    }
}
