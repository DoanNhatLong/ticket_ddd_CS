using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Domain.Otp;

/// <summary>
/// Keeps each customer's one-time code, with its wrong-guess count, until it runs out.
/// A customer has at most one code at a time.
/// Every method fails with <see cref="OtpErrors.StoreUnavailable"/> when the store cannot be reached.
/// </summary>
public interface IOtpStore
{
    /// <summary>
    /// Stores <paramref name="code"/> as the customer's code for <see cref="OtpPolicy.Lifetime"/>,
    /// replacing any earlier code and resetting the wrong-guess count.
    /// </summary>
    Task<Result> SendAsync(int customerId, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks <paramref name="code"/> against the customer's code following <see cref="OtpPolicy"/>:
    /// a right code is used up, a wrong one is counted, and <see cref="OtpPolicy.MaxAttempts"/> wrong
    /// guesses lock the code.
    /// </summary>
    Task<Result<OtpVerifyResult>> VerifyAsync(
        int customerId,
        string code,
        OtpVerifyMode mode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the state of the customer's code.
    /// </summary>
    Task<Result<OtpStatus>> GetStatusAsync(int customerId, CancellationToken cancellationToken = default);
}
