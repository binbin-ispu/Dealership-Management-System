namespace DomainModel.Entities;

public sealed class Brand
{
    public int BrandId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}
