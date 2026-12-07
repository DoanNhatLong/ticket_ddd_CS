using MediatR;
using TrainBooking.Application.Abstractions;
using TrainBooking.Domain.Abstractions;

namespace TrainBooking.Application.Promotions.Commands.ClaimPromotion;

/// <summary>
/// Claims one unit of a promotion for the customer. <paramref name="ServedBy"/> names the API copy
/// handling the request, so the claims show how the load was spread.
/// </summary>
public sealed record ClaimPromotionCommand(int? CustomerId, string Code, string ServedBy)
    : IRequest<Result<ClaimPromotionResponse>>, ICustomerRequest;

public sealed record ClaimPromotionResponse(int ClaimId, string Code, int RemainingQuantity, string ServedBy);
