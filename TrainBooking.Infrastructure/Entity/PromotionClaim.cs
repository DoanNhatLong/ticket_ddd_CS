namespace TrainBooking.Infrastructure.Entity;

public partial class PromotionClaim
{
    public int Id { get; set; }

    public int PromotionId { get; set; }

    public int UserId { get; set; }

    public string ServedBy { get; set; } = null!;

    public DateTime? ClaimedAt { get; set; }
}
