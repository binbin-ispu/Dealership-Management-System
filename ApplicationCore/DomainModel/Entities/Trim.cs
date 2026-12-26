namespace DomainModel.Entities;

public sealed class Trim
{
    public int TrimId { get; set; }
    public int ModelId { get; set; }
    public Model Model { get; set; } = null!;
    public string TrimName { get; set; } = string.Empty;
    public decimal EngineVolume { get; set; }
    public int Horsepower { get; set; }
    public string Transmission { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
}
