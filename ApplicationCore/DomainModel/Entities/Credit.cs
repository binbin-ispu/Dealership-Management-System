namespace DomainModel.Entities;

public sealed class Credit
{
    public int CreditId { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public decimal DownPayment { get; set; }
    public decimal Amount { get; set; }
    public decimal AnnualRate { get; set; }
    public int Months { get; set; }
    public decimal MonthlyPayment { get; set; }
}
