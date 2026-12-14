using MediatR;
using TrainBooking.Application.Abstractions;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Otp.Queries.GetOtpStatus;

/// <summary>
/// The state of the customer's current code, without the code itself.
/// </summary>
public sealed record GetOtpStatusQuery(int? CustomerId) : IRequest<Result<OtpStatusResponse>>, ICustomerRequest;

public sealed record OtpStatusResponse(bool Active, int Attempts, int MaxAttempts, int SecondsLeft);
