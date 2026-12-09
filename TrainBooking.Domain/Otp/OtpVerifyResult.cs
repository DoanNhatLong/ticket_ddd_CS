namespace TrainBooking.Domain.Otp;

/// <summary>
/// Result of entering a code: the outcome and how many wrong guesses are still allowed.
/// </summary>
public sealed record OtpVerifyResult(OtpVerifyOutcome Outcome, int AttemptsLeft);
