namespace DomainModel.Entities;

public sealed class User
{
    public int UserId { get; set; }
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }
}
