using InventoryApp.Client.Models;

namespace InventoryApp.Client.Services;

public class UserSession
{
    // Ugyanazok a nevek, mint a backend UserRole enumjában
    public const string Admin = "Adminisztrator";
    public const string Leltarozo = "Leltarozo";
    public const string Kiertekelo = "Kiertekelo";

    public LoginResponse? Current { get; private set; }

    public bool IsLoggedIn => Current is not null;
    public string Role => Current?.Role ?? string.Empty;

    // Jogosultságok egy helyen
    public bool CanScan => Role is Admin or Leltarozo;
    public bool CanImport => Role is Admin;
    public bool CanViewReports => Role is Admin or Kiertekelo;
    public bool CanManageZones => Role is Admin;
    public bool CanManageUsers => Role is Admin;
    public bool CanManageAssetStatus => Role is Admin;
    public bool CanManageAssetTypes => Role is Admin;
    public bool CanVoidScan(int? scanUserId) =>
        Role is Admin || (Role is Leltarozo && scanUserId != null && scanUserId == Current?.UserId);

    public string RoleDisplayName => Role switch
    {
        Admin => "Adminisztrátor",
        Leltarozo => "Leltározó",
        Kiertekelo => "Kiértékelő",
        _ => Role
    };

    public event EventHandler? SignedIn;
    public event EventHandler? SignedOut;

    public void SignIn(LoginResponse login)
    {
        Current = login;
        SignedIn?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        Current = null;
        SignedOut?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Expired;

    public void Expire()
    {
        if (Current is null) return;
        Current = null;
        Expired?.Invoke(this, EventArgs.Empty);
    }
}