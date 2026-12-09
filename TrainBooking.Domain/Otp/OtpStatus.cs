namespace TrainBooking.Domain.Otp;

/// <summary>
/// The customer's current code as stored, without revealing the code itself.
/// <paramref name="Active"/> is false when no code is waiting (never sent, used, or run out).
/// </summary>
public sealed record OtpStatus(bool Active, int Attempts, TimeSpan TimeLeft);
