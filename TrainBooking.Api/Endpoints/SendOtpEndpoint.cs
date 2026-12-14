using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Otp.Commands.SendOtp;

namespace TrainBooking.Api.Endpoints;

/// <summary>
/// Sends the customer in the <c>X-Customer-Id</c> header a new one-time code (Redis MULTI/EXEC demo).
/// The code is returned in the response because there is no SMS or email in this demo.
/// </summary>
public class SendOtpEndpoint : EndpointWithoutRequest<SendOtpResponse>
{
    private readonly ISender _sender;

    public SendOtpEndpoint(ISender sender)
    {
        _sender = sender;
    }

    public override void Configure()
    {
        Post("/api/otp");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await _sender.Send(new SendOtpCommand(CustomerHeader.Read(HttpContext)), ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendAsync(result.Value, StatusCodes.Status201Created, ct);
    }
}
