namespace AddisEats.Api.Models;

public class User
{
    public string PasswordHash { get; set; } = string.Empty; public string PhoneNumber { get; set; } = string.Empty;
    public string PasswrodHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
}
