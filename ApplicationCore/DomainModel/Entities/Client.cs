namespace DomainModel.Entities;

public sealed class Client
{
    public int ClientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Passport { get; set; } = string.Empty;
}
