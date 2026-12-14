using MediatR;
using TrainBooking.Application.Abstractions;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Otp.Commands.VerifyOtp;

/// <summary>
/// Checks a code the customer entered. <paramref name="Mode"/> is "lua" (atomic, the default) or
/// "naive" (deliberately unsafe, for the concurrency experiment).
/// </summary>
public sealed record VerifyOtpCommand(int? CustomerId, string? Code, string? Mode)
    : IRequest<Result<VerifyOtpResponse>>, ICustomerRequest;

/// <summary>
/// <paramref name="Outcome"/> is Verified, Wrong, Locked or Expired. Every outcome is a normal answer,
/// not an error, so the experiment can count them.
/// </summary>
public sealed record VerifyOtpResponse(string Outcome, int AttemptsLeft, string Mode);
