namespace DomainModel.Entities;

public sealed class TradeIn
{
    public int TradeInId { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public string BrandModel { get; set; } = string.Empty;
    public int ProdYear { get; set; }
    public int Mileage { get; set; }
    public decimal EstimatedValue { get; set; }
}
