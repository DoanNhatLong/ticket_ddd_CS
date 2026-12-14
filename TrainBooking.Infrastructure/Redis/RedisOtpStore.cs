using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Otp;

namespace TrainBooking.Infrastructure.Redis;

/// <summary>
/// Redis implementation of <see cref="IOtpStore"/>. Each customer's code is one hash
/// <c>TrainBooking:otp:{customerId}</c> with the fields <c>code</c> and <c>attempts</c> (wrong guesses),
/// expiring after <see cref="OtpPolicy.Lifetime"/>.
/// <list type="bullet">
/// <item>Sending only writes, so a MULTI/EXEC transaction is enough: the three writes run as one block.</item>
/// <item>Checking must read, decide and then write. In <see cref="OtpVerifyMode.Lua"/> mode a Lua script does
/// all of it as one atomic step. <see cref="OtpVerifyMode.Naive"/> mode does the same with separate
/// commands and is deliberately unsafe under concurrent requests (experiment).</item>
/// </list>
/// </summary>
internal sealed class RedisOtpStore : IOtpStore
{
    private const string KeyPrefix = "TrainBooking:otp:";
    private const string CodeField = "code";
    private const string AttemptsField = "attempts";

    // Widens the gap between reading and writing in naive mode so the race shows up. Experiment only.
    private static readonly TimeSpan NaiveSimulatedWork = TimeSpan.FromMilliseconds(50);

    // KEYS[1] = OTP hash, ARGV[1] = entered code, ARGV[2] = max wrong guesses.
    // Returns { outcome, attemptsLeft }.
    private const string VerifyScript = """
        local code = redis.call('HGET', KEYS[1], 'code')
        if not code then
            return { 'Expired', 0 }
        end
        local max = tonumber(ARGV[2])
        local attempts = tonumber(redis.call('HGET', KEYS[1], 'attempts') or '0')
        if attempts >= max then
            return { 'Locked', 0 }
        end
        if code == ARGV[1] then
            redis.call('DEL', KEYS[1])
            return { 'Verified', 0 }
        end
        attempts = redis.call('HINCRBY', KEYS[1], 'attempts', 1)
        if attempts >= max then
            return { 'Locked', 0 }
        end
        return { 'Wrong', max - attempts }
        """;

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisOtpStore> _logger;

    public RedisOtpStore(IConnectionMultiplexer redis, ILogger<RedisOtpStore> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<Result> SendAsync(int customerId, string code, CancellationToken cancellationToken = default)
    {
        try
        {
            var key = KeyFor(customerId);
            var transaction = _redis.GetDatabase().CreateTransaction();

            // Queued, not run yet: MULTI ... EXEC sends them together when ExecuteAsync is called.
            _ = transaction.KeyDeleteAsync(key);
            _ = transaction.HashSetAsync(key, [new HashEntry(CodeField, code), new HashEntry(AttemptsField, 0)]);
            _ = transaction.KeyExpireAsync(key, OtpPolicy.Lifetime);

            await transaction.ExecuteAsync();
            return Result.Success();
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            return Unavailable(exception, customerId);
        }
    }

    public async Task<Result<OtpVerifyResult>> VerifyAsync(
        int customerId,
        string code,
        OtpVerifyMode mode,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return mode == OtpVerifyMode.Lua
                ? await VerifyWithLuaAsync(customerId, code)
                : await VerifyNaivelyAsync(customerId, code, cancellationToken);
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            return Unavailable(exception, customerId);
        }
    }

    public async Task<Result<OtpStatus>> GetStatusAsync(int customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            var database = _redis.GetDatabase();
            var key = KeyFor(customerId);

            var fields = (await database.HashGetAllAsync(key)).ToDictionary();
            var timeLeft = await database.KeyTimeToLiveAsync(key);

            if (!fields.ContainsKey(CodeField))
                return new OtpStatus(false, 0, TimeSpan.Zero);

            var attempts = fields.TryGetValue(AttemptsField, out var value) ? (int)value : 0;
            return new OtpStatus(true, attempts, timeLeft ?? TimeSpan.Zero);
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            return Unavailable(exception, customerId);
        }
    }

    private async Task<OtpVerifyResult> VerifyWithLuaAsync(int customerId, string code)
    {
        // StackExchange.Redis sends EVALSHA and falls back to EVAL when Redis does not know the script yet.
        var result = (RedisResult[])(await _redis.GetDatabase().ScriptEvaluateAsync(
            VerifyScript,
            [KeyFor(customerId)],
            [code, OtpPolicy.MaxAttempts]))!;

        var outcome = Enum.Parse<OtpVerifyOutcome>((string)result[0]!);
        return new OtpVerifyResult(outcome, (int)result[1]);
    }

    /// <summary>
    /// The same rules as the Lua script, as separate commands. Concurrent requests all read the same
    /// state before any of them writes, so one code can be used many times and wrong guesses are lost.
    /// </summary>
    private async Task<OtpVerifyResult> VerifyNaivelyAsync(int customerId, string code, CancellationToken cancellationToken)
    {
        var database = _redis.GetDatabase();
        var key = KeyFor(customerId);

        var fields = (await database.HashGetAllAsync(key)).ToDictionary();
        await Task.Delay(NaiveSimulatedWork, cancellationToken);

        if (!fields.TryGetValue(CodeField, out var storedCode))
            return new OtpVerifyResult(OtpVerifyOutcome.Expired, 0);

        var attempts = fields.TryGetValue(AttemptsField, out var value) ? (int)value : 0;
        if (attempts >= OtpPolicy.MaxAttempts)
            return new OtpVerifyResult(OtpVerifyOutcome.Locked, 0);

        if (storedCode == code)
        {
            await database.KeyDeleteAsync(key);
            return new OtpVerifyResult(OtpVerifyOutcome.Verified, 0);
        }

        // Writes "what was read + 1": concurrent wrong guesses overwrite each other's count.
        // If the key was deleted meanwhile, this recreates it without a code (seen as no code) and without
        // a TTL; the next send replaces it.
        attempts++;
        await database.HashSetAsync(key, AttemptsField, attempts);

        return attempts >= OtpPolicy.MaxAttempts
            ? new OtpVerifyResult(OtpVerifyOutcome.Locked, 0)
            : new OtpVerifyResult(OtpVerifyOutcome.Wrong, OtpPolicy.MaxAttempts - attempts);
    }

    private Error Unavailable(Exception exception, int customerId)
    {
        _logger.LogWarning(exception, "OTP store unavailable for customer {CustomerId}", customerId);
        return OtpErrors.StoreUnavailable;
    }

    private static bool IsUnavailable(Exception exception) =>
        exception is RedisException or TimeoutException;

    private static RedisKey KeyFor(int customerId) => $"{KeyPrefix}{customerId}";
}
