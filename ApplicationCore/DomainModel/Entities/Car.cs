namespace DomainModel.Entities;

public sealed class Car
{
    public int CarId { get; set; }
    public int TrimId { get; set; }
    public Trim Trim { get; set; } = null!;
    public string Vin { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int ProdYear { get; set; }
    public int Mileage { get; set; }
    public decimal Price { get; set; }
    public bool IsSold { get; set; }
    public string? PhotoUrl { get; set; }
}
