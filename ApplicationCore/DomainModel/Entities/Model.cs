namespace DomainModel.Entities;

public sealed class Model
{
    public int ModelId { get; set; }
    public int BrandId { get; set; }
    public Brand Brand { get; set; } = null!;
    public string ModelName { get; set; } = string.Empty;
    public string BodyType { get; set; } = string.Empty;
}
