namespace TrainBooking.Domain.Promotions;

public interface IPromotionRepository
{
    Task<Promotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the promotion's remaining quantity and records who claimed it and which API copy served it.
    /// Returns the id of the new claim.
    /// </summary>
    Task<int> SaveClaimAsync(
        Promotion promotion,
        int customerId,
        string servedBy,
        CancellationToken cancellationToken = default);
}
