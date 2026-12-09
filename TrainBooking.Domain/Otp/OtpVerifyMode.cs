namespace TrainBooking.Domain.Otp;

/// <summary>
/// How a code is checked (experiment). Both follow the same rules; only <see cref="Lua"/> keeps them
/// when requests arrive at the same time.
/// </summary>
public enum OtpVerifyMode
{
    /// <summary>Read, compare and update in one atomic step (a Redis Lua script).</summary>
    Lua,

    /// <summary>
    /// Deliberately unsafe: read, compare and update as separate commands, so concurrent requests can
    /// all pass the same check (one code used many times, more wrong guesses than allowed).
    /// </summary>
    Naive
}
