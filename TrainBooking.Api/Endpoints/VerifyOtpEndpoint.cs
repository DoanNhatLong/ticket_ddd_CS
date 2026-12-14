using FastEndpoints;
using MediatR;
using TrainBooking.Api.Http;
using TrainBooking.Application.Otp.Commands.VerifyOtp;

namespace TrainBooking.Api.Endpoints;

/// <param name="Code">The code the customer entered.</param>
/// <param name="Mode">"lua" (atomic, default) or "naive" (deliberately unsafe, experiment).</param>
public sealed record VerifyOtpRequest(string? Code, string? Mode);

/// <summary>
/// Checks a code entered by the customer in the <c>X-Customer-Id</c> header (Redis Lua demo).
/// Every outcome (Verified, Wrong, Locked, Expired) is answered with 200.
/// </summary>
public class VerifyOtpEndpoint : Endpoint<VerifyOtpRequest, VerifyOtpResponse>
{
    private readonly ISender _sender;

    public VerifyOtpEndpoint(ISender sender)
    {
        _sender = sender;
    }

    public override void Configure()
    {
        Post("/api/otp/verify");
        AllowAnonymous();
    }

    public override async Task HandleAsync(VerifyOtpRequest request, CancellationToken ct)
    {
        var command = new VerifyOtpCommand(CustomerHeader.Read(HttpContext), request.Code, request.Mode);
        var result = await _sender.Send(command, ct);

        if (result.IsFailure)
        {
            await HttpContext.SendErrorAsync(result.Error, ct);
            return;
        }

        await SendOkAsync(result.Value, ct);
    }
}
