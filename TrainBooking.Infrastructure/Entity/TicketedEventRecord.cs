namespace TrainBooking.Infrastructure.Entity;

public partial class TicketedEventRecord
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public int TotalTickets { get; set; }

    public int AvailableTickets { get; set; }
}
