using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Otp.Queries.GetOtpStatus;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// The state of the current code of the customer in the <c>X-Customer-Id</c> header, without the code.
/// </summary>
public class GetOtpStatusEndpoint : EndpointWithoutRequest<OtpStatusResponse>
{
    private readonly ISender _sender;

    public GetOtpStatusEndpoint(ISender sender)
    {
        _sender = sender;
    }

    public override void Configure()
    {
        Get("/api/otp");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _sender.Send(new GetOtpStatusQuery(CustomerHeader.Read(HttpContext)), ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendOkAsync(result.Value, ct);
    }
}
