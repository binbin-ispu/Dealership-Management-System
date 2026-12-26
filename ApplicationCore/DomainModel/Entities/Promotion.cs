namespace DomainModel.Entities;

public sealed class Promotion
{
    public int PromotionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}
