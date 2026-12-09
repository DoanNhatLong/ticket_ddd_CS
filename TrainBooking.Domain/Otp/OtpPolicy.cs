namespace TrainBooking.Domain.Otp;

/// <summary>
/// Rules of a one-time code (OTP): how long it lives and how many wrong guesses lock it.
/// </summary>
public static class OtpPolicy
{
    /// <summary>Number of digits in a code.</summary>
    public const int CodeLength = 6;

    /// <summary>Wrong guesses after which the code is locked until it runs out.</summary>
    public const int MaxAttempts = 3;

    /// <summary>How long a code stays usable after it was sent.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(120);

    /// <summary>True when <paramref name="code"/> is exactly <see cref="CodeLength"/> ASCII digits.</summary>
    public static bool IsWellFormed(string? code) =>
        code is { Length: CodeLength } && code.All(char.IsAsciiDigit);
}
