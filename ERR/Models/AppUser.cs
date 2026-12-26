using Microsoft.AspNetCore.Identity;

namespace ERR.Models;

public class AppUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public string? Address { get; set; }
    public string? OrgName { get; set; }
    public string Status { get; set; } = Statuses.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public static class AppRoles
{
    public const string Donor = "Donor", Beneficiary = "Beneficiary", Admin = "Admin";
    public static readonly string[] All = [Donor, Beneficiary, Admin];
}
