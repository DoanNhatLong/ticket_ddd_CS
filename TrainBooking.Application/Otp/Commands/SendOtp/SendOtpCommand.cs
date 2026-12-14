using MediatR;
using TrainBooking.Application.Abstractions;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Otp.Commands.SendOtp;

/// <summary>
/// Sends the customer a new one-time code, replacing any earlier one.
/// </summary>
public sealed record SendOtpCommand(int? CustomerId) : IRequest<Result<SendOtpResponse>>, ICustomerRequest;

/// <summary>
/// The code is returned in the response because this is a demo: there is no SMS or email to send it by.
/// </summary>
public sealed record SendOtpResponse(string Code, int ExpiresInSeconds, int MaxAttempts);
