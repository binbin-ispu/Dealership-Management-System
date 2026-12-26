namespace DomainModel.Entities;

public sealed class OrderService
{
    public int OrderServiceId { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ServiceId { get; set; }
    public AdditionalService Service { get; set; } = null!;
    public decimal PriceAtMoment { get; set; }
}
