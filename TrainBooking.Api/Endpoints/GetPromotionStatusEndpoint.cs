using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Promotions.Queries.GetPromotionStatus;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// Shows what is left of a promotion and how many claims each API copy recorded (concurrency experiment).
/// </summary>
public class GetPromotionStatusEndpoint : EndpointWithoutRequest<PromotionStatusResponse>
{
    private readonly ISender _sender;

    public GetPromotionStatusEndpoint(ISender sender)
    {
        _sender = sender;
    }

    public override void Configure()
    {
        Get("/api/promotions/{code}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _sender.Send(new GetPromotionStatusQuery(Route<string>("code")!), ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendOkAsync(result.Value, ct);
    }
}
