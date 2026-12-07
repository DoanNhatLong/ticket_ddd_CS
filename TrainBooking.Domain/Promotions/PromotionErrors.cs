using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Domain.Promotions;

public static class PromotionErrors
{
    public static readonly Error NotFound = Error.NotFound(
        "Promotion.NotFound",
        "No promotion with that code exists.");

    public static readonly Error SoldOut = Error.Conflict(
        "Promotion.SoldOut",
        "All claims of this promotion have been taken.");
}
