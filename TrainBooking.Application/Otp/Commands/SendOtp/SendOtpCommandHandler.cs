using System.Security.Cryptography;
using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Otp;

namespace TrainBooking.Application.Otp.Commands.SendOtp;

public sealed class SendOtpCommandHandler : IRequestHandler<SendOtpCommand, Result<SendOtpResponse>>
{
    private readonly IOtpStore _otpStore;

    public SendOtpCommandHandler(IOtpStore otpStore)
    {
        _otpStore = otpStore;
    }

    public async Task<Result<SendOtpResponse>> Handle(SendOtpCommand command, CancellationToken cancellationToken)
    {
        var code = NewCode();

        // CustomerAuthenticationBehavior guarantees a known customer.
        var sent = await _otpStore.SendAsync(command.CustomerId!.Value, code, cancellationToken);
        if (sent.IsFailure)
            return sent.Error;

        return new SendOtpResponse(code, (int)OtpPolicy.Lifetime.TotalSeconds, OtpPolicy.MaxAttempts);
    }

    /// <summary>
    /// A random code of <see cref="OtpPolicy.CodeLength"/> digits, leading zeros included.
    /// </summary>
    private static string NewCode()
    {
        var upperBound = (int)Math.Pow(10, OtpPolicy.CodeLength);
        return RandomNumberGenerator.GetInt32(upperBound).ToString($"D{OtpPolicy.CodeLength}");
    }
}
