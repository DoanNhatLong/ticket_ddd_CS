namespace TrainBooking.Domain.Otp;

/// <summary>
/// What happened when a customer entered a code.
/// </summary>
public enum OtpVerifyOutcome
{
    /// <summary>The code was right; it is used up and cannot be used again.</summary>
    Verified,

    /// <summary>The code was wrong; the customer may try again.</summary>
    Wrong,

    /// <summary>Too many wrong guesses; the code is refused, even a right one, until it runs out.</summary>
    Locked,

    /// <summary>No code is waiting: never sent, already used, or run out.</summary>
    Expired
}
