using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Otp;

namespace TrainBooking.Application.Otp.Commands.VerifyOtp;

public sealed class VerifyOtpCommandHandler : IRequestHandler<VerifyOtpCommand, Result<VerifyOtpResponse>>
{
    private readonly IOtpStore _otpStore;

    public VerifyOtpCommandHandler(IOtpStore otpStore)
    {
        _otpStore = otpStore;
    }

    public async Task<Result<VerifyOtpResponse>> Handle(VerifyOtpCommand command, CancellationToken cancellationToken)
    {
        if (!OtpPolicy.IsWellFormed(command.Code))
            return OtpErrors.InvalidCode;

        if (!TryParseMode(command.Mode, out var mode))
            return OtpErrors.InvalidMode;

        // CustomerAuthenticationBehavior guarantees a known customer.
        var verified = await _otpStore.VerifyAsync(command.CustomerId!.Value, command.Code!, mode, cancellationToken);
        if (verified.IsFailure)
            return verified.Error;

        return new VerifyOtpResponse(
            verified.Value.Outcome.ToString(),
            verified.Value.AttemptsLeft,
            mode.ToString().ToLowerInvariant());
    }

    private static bool TryParseMode(string? text, out OtpVerifyMode mode)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            mode = OtpVerifyMode.Lua;
            return true;
        }

        // Only the names are accepted, not numbers such as "1".
        return Enum.TryParse(text, ignoreCase: true, out mode)
            && Enum.IsDefined(mode)
            && !char.IsDigit(text.Trim()[0]);
    }
}
