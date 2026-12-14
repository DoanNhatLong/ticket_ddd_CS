using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Otp;

namespace TrainBooking.Application.Otp.Queries.GetOtpStatus;

public sealed class GetOtpStatusQueryHandler : IRequestHandler<GetOtpStatusQuery, Result<OtpStatusResponse>>
{
    private readonly IOtpStore _otpStore;

    public GetOtpStatusQueryHandler(IOtpStore otpStore)
    {
        _otpStore = otpStore;
    }

    public async Task<Result<OtpStatusResponse>> Handle(GetOtpStatusQuery query, CancellationToken cancellationToken)
    {
        // CustomerAuthenticationBehavior guarantees a known customer.
        var status = await _otpStore.GetStatusAsync(query.CustomerId!.Value, cancellationToken);
        if (status.IsFailure)
            return status.Error;

        return new OtpStatusResponse(
            status.Value.Active,
            status.Value.Attempts,
            OtpPolicy.MaxAttempts,
            (int)Math.Ceiling(status.Value.TimeLeft.TotalSeconds));
    }
}
