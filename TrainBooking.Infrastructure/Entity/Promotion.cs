namespace TrainBooking.Infrastructure.Entity;

public partial class Promotion
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public int TotalQuantity { get; set; }

    public int RemainingQuantity { get; set; }
}
