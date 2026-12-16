using System.Security.Cryptography;
using System.Text;
using ERR.Data;
using ERR.Models;
using Microsoft.EntityFrameworkCore;

namespace ERR.Services;

public class OtpService(AppDbContext db, IConfiguration cfg)
{
    public const int Expiry = 10, Cooldown = 60, MaxAttempts = 5;

    string Hash(string userId, string purpose, string code)
    {
        using var h = new HMACSHA256(Encoding.UTF8.GetBytes(cfg["Otp:Secret"] ?? "err"));
        return Convert.ToHexString(h.ComputeHash(Encoding.UTF8.GetBytes($"{userId}:{purpose}:{code}")));
    }

    public async Task<int> WaitSecondsAsync(string userId, string purpose)
    {
        var last = await db.OtpCodes.Where(o => o.UserId == userId && o.Purpose == purpose)
            .OrderByDescending(o => o.CreatedAt).Select(o => (DateTime?)o.CreatedAt).FirstOrDefaultAsync();
        return last is null ? 0 : Math.Max(0, Cooldown - (int)(DateTime.UtcNow - last.Value).TotalSeconds);
    }

    public async Task<string?> IssueAsync(string userId, string purpose)
    {
        if (await WaitSecondsAsync(userId, purpose) > 0) return null;

        db.OtpCodes.RemoveRange(db.OtpCodes.Where(o => o.UserId == userId && o.Purpose == purpose));
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        var now = DateTime.UtcNow;
        db.OtpCodes.Add(new OtpCode
        {
            UserId = userId, Purpose = purpose, CodeHash = Hash(userId, purpose, code),
            CreatedAt = now, ExpiresAt = now.AddMinutes(Expiry)
        });
        await db.SaveChangesAsync();
        return code;
    }

    public async Task<bool> VerifyAsync(string userId, string purpose, string code)
    {
        var otp = await db.OtpCodes.FirstOrDefaultAsync(o => o.UserId == userId && o.Purpose == purpose);
        if (otp is null || otp.ExpiresAt < DateTime.UtcNow || otp.Attempts >= MaxAttempts) return false;

        var ok = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(otp.CodeHash), Encoding.UTF8.GetBytes(Hash(userId, purpose, code)));
        if (ok) db.OtpCodes.Remove(otp); else otp.Attempts++;
        await db.SaveChangesAsync();
        return ok;
    }
}
