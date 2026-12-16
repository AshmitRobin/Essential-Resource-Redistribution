namespace ERR.Models;

public class OtpCode
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int Attempts { get; set; }
}

public static class OtpPurpose
{
    public const string Verify = "Verify", Reset = "Reset";
}
