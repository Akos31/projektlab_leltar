namespace InventoryApp.Client.Models;

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public string Username { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int UserId { get; set; }

    // Igaz, ha ideiglenes jelszóval lépett be: ilyenkor nincs token,
    // előbb új jelszót kell beállítani.
    public bool MustChangePassword { get; set; }
}