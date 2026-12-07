using MediatR;
using TrainBooking.Domain.Abstractions;
using TrainBooking.Domain.Promotions;

namespace TrainBooking.Application.Promotions.Queries.GetPromotionStatus;

/// <summary>
/// The stored state of a promotion: what is left and who handed out the claims.
/// </summary>
public sealed record GetPromotionStatusQuery(string Code) : IRequest<Result<PromotionStatusResponse>>;

public sealed record PromotionStatusResponse(
    string Code,
    int TotalQuantity,
    int RemainingQuantity,
    int ClaimCount,
    IReadOnlyList<PromotionClaimCount> ClaimsByServer);
