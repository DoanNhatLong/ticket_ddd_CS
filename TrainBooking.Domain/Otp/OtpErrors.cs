using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Domain.Otp;

public static class OtpErrors
{
    public static readonly Error InvalidCode = Error.Validation(
        "Otp.InvalidCode",
        $"The code must be exactly {OtpPolicy.CodeLength} digits.");

    public static readonly Error InvalidMode = Error.Validation(
        "Otp.InvalidMode",
        "The mode must be 'lua' or 'naive'.");

    public static readonly Error StoreUnavailable = Error.Unavailable(
        "Otp.StoreUnavailable",
        "Codes cannot be sent or checked right now. Try again later.");
}
