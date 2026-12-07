namespace TrainBooking.Domain.Promotions;

/// <summary>
/// How many claims of a promotion one API copy has recorded.
/// </summary>
public sealed record PromotionClaimCount(string ServedBy, int Claims);
