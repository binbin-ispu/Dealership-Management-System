namespace DomainModel.Entities;

public sealed class Order
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int CarId { get; set; }
    public Car Car { get; set; } = null!;
    public int? PromotionId { get; set; }
    public Promotion? Promotion { get; set; }
    public int? TradeInId { get; set; }
    public TradeIn? TradeIn { get; set; }
    public Credit? Credit { get; set; }
    public decimal CarPriceAtMoment { get; set; }
    public decimal DiscountPercentAtMoment { get; set; }
    public decimal TotalPrice { get; set; }
    public string DocumentJson { get; set; } = string.Empty;
    public List<OrderService> Services { get; set; } = [];
}
