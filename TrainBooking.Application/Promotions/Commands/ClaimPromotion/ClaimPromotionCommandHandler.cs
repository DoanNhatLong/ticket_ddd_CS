using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Promotions;

namespace TrainBooking.Application.Promotions.Commands.ClaimPromotion;

/// <summary>
/// CONCURRENCY EXPERIMENT, step 1: deliberately unsafe. It reads the remaining quantity, then writes
/// back "what was read minus one" without any lock or version check. Requests running at the same
/// time read the same value, so updates are lost and the promotion is over-claimed.
/// </summary>
public sealed class ClaimPromotionCommandHandler
    : IRequestHandler<ClaimPromotionCommand, Result<ClaimPromotionResponse>>
{
    // Widens the gap between reading and writing so the race shows up every time. Experiment only.
    private static readonly TimeSpan SimulatedWork = TimeSpan.FromMilliseconds(100);

    private readonly IPromotionRepository _promotionRepository;

    public ClaimPromotionCommandHandler(IPromotionRepository promotionRepository)
    {
        _promotionRepository = promotionRepository;
    }

    public async Task<Result<ClaimPromotionResponse>> Handle(
        ClaimPromotionCommand command,
        CancellationToken cancellationToken)
    {
        var promotion = await _promotionRepository.GetByCodeAsync(command.Code, cancellationToken);
        if (promotion is null)
            return PromotionErrors.NotFound;

        var claimed = promotion.Claim();
        if (claimed.IsFailure)
            return claimed.Error;

        await Task.Delay(SimulatedWork, cancellationToken);

        // CustomerAuthenticationBehavior guarantees a known customer.
        var claimId = await _promotionRepository.SaveClaimAsync(
            promotion,
            command.CustomerId!.Value,
            command.ServedBy,
            cancellationToken);

        return new ClaimPromotionResponse(claimId, promotion.Code, promotion.RemainingQuantity, command.ServedBy);
    }
}
