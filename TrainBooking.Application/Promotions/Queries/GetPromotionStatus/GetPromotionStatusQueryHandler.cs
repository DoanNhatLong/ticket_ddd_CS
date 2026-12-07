using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Promotions;

namespace TrainBooking.Application.Promotions.Queries.GetPromotionStatus;

public sealed class GetPromotionStatusQueryHandler
    : IRequestHandler<GetPromotionStatusQuery, Result<PromotionStatusResponse>>
{
    private readonly IPromotionRepository _promotionRepository;

    public GetPromotionStatusQueryHandler(IPromotionRepository promotionRepository)
    {
        _promotionRepository = promotionRepository;
    }

    public async Task<Result<PromotionStatusResponse>> Handle(
        GetPromotionStatusQuery query,
        CancellationToken cancellationToken)
    {
        var promotion = await _promotionRepository.GetByCodeAsync(query.Code, cancellationToken);
        if (promotion is null)
            return PromotionErrors.NotFound;

        var byServer = await _promotionRepository.GetClaimCountsAsync(promotion.Id, cancellationToken);

        return new PromotionStatusResponse(
            promotion.Code,
            promotion.TotalQuantity,
            promotion.RemainingQuantity,
            byServer.Sum(count => count.Claims),
            byServer);
    }
}
