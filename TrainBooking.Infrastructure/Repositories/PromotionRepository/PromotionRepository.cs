using Microsoft.EntityFrameworkCore;
using TrainBooking.Domain.Promotions;
using TrainBooking.Infrastructure.Entity;
using DomainPromotion = TrainBooking.Domain.Promotions.Promotion;

namespace TrainBooking.Infrastructure.Repositories.PromotionRepository;

/// <summary>
/// EF Core implementation of <see cref="IPromotionRepository"/>.
/// CONCURRENCY EXPERIMENT, step 1: deliberately without lock or version check.
/// </summary>
internal sealed class PromotionRepository : IPromotionRepository
{
    private readonly AppDbContext _context;

    public PromotionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DomainPromotion?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        // A plain SELECT: it does not lock the row.
        var record = await _context.Promotions
            .AsNoTracking()
            .SingleOrDefaultAsync(p => p.Code == code, cancellationToken);

        return record is null
            ? null
            : DomainPromotion.Rehydrate(record.Id, record.Code, record.TotalQuantity, record.RemainingQuantity);
    }

    public async Task<IReadOnlyList<PromotionClaimCount>> GetClaimCountsAsync(
        int promotionId,
        CancellationToken cancellationToken = default)
    {
        var counts = await _context.PromotionClaims
            .Where(c => c.PromotionId == promotionId)
            .GroupBy(c => c.ServedBy)
            .Select(g => new { ServedBy = g.Key, Claims = g.Count() })
            .OrderBy(g => g.ServedBy)
            .ToListAsync(cancellationToken);

        return counts.Select(c => new PromotionClaimCount(c.ServedBy, c.Claims)).ToList();
    }

    public async Task<int> SaveClaimAsync(
        DomainPromotion promotion,
        int customerId,
        string servedBy,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // Writes the absolute value computed from the earlier read: this is the lost update.
        // The update comes before the insert so concurrent claims queue on the row instead of deadlocking.
        await _context.Promotions
            .Where(p => p.Id == promotion.Id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(p => p.RemainingQuantity, promotion.RemainingQuantity),
                cancellationToken);

        var claim = new PromotionClaim
        {
            PromotionId = promotion.Id,
            UserId = customerId,
            ServedBy = servedBy
        };
        _context.PromotionClaims.Add(claim);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return claim.Id;
    }
}
