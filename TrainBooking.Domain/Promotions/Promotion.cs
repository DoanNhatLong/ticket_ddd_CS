using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Domain.Promotions;

/// <summary>
/// A promotion with a limited number of claims.
/// </summary>
public sealed class Promotion : Entity
{
    private Promotion(int id, string code, int totalQuantity, int remainingQuantity)
        : base(id)
    {
        Code = code;
        TotalQuantity = totalQuantity;
        RemainingQuantity = remainingQuantity;
    }

    public string Code { get; }

    public int TotalQuantity { get; }

    public int RemainingQuantity { get; private set; }

    public static Promotion Rehydrate(int id, string code, int totalQuantity, int remainingQuantity) =>
        new(id, code, totalQuantity, remainingQuantity);

    /// <summary>
    /// Takes one claim. The rule is only as good as the <see cref="RemainingQuantity"/> it is checked
    /// against: if that value is stale, the promotion is over-claimed.
    /// </summary>
    public Result Claim()
    {
        if (RemainingQuantity <= 0)
            return PromotionErrors.SoldOut;

        RemainingQuantity--;
        return Result.Success();
    }
}
